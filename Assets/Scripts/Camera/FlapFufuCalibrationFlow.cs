using System;
using System.Collections;
using System.Reflection;
using Mediapipe.Tasks.Vision.PoseLandmarker;
using Mediapipe.Unity.Sample.PoseLandmarkDetection;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class FlapFufuCalibrationFlow : MonoBehaviour
{
    public enum Stage
    {
        WaitFlap,
        WaitDive,
        WaitStartPose,
        Done
    }

    [Header("References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private PoseGestureController gestureController;
    [SerializeField] private PoseLandmarkerRunner poseRunner;
    [SerializeField] private BirdController bird;
    [SerializeField] private GameObject calibrationPanel;
    [SerializeField] private Button startButton;

    [Header("UI Teks")]
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private TextMeshProUGUI counterText;

    [Header("Visual Animasi Pose (Gantian Muncul)")]
    [SerializeField] private Image flapGuideImage;
    [SerializeField] private CanvasGroup flapGuideGroup;
    [SerializeField] private Sprite[] flapSprites; // Tegap -> Transisi 1 -> Transisi 1.1 -> Pose Terbang

    [SerializeField] private Image diveGuideImage;
    [SerializeField] private CanvasGroup diveGuideGroup;
    [SerializeField] private Sprite[] diveSprites; // Tegap -> Transisi 1 -> Transisi 1.2 -> Pose Turun

    [SerializeField] private Image startPoseGuideImage;
    [SerializeField] private CanvasGroup startPoseGuideGroup;
    [SerializeField] private Sprite[] startPoseSprites; // Animasi pose start (tangan di atas)

    [SerializeField] private float frameInterval = 0.28f;
    [SerializeField] private Color activeTint = Color.white;
    [SerializeField] private Color inactiveTint = new Color(1f, 1f, 1f, 0f);

    [Header("Aturan Kalibrasi (3 Siklus = 6 Langkah)")]
    [SerializeField] private int requiredCycles = 3; // 3 x 2 = 6 langkah
    [SerializeField] private float flapCooldown = 0.55f;
    [SerializeField] private float diveHoldSeconds = 0.45f;
    [Range(0.1f, 0.8f)] [SerializeField] private float emaAlpha = 0.35f;

    [Header("Dive Detection (Landmark Fallback)")]
    [SerializeField] private float diveMaxWristDistRatio = 0.55f;
    [SerializeField] private float diveMinRelShoulderY = -0.10f;
    [SerializeField] private float diveMaxRelShoulderY = 0.48f;

    [Header("Start Pose Gate")]
    [SerializeField] private float startPoseHoldSeconds = 0.45f;
    [Range(0.02f, 0.35f)] [SerializeField] private float minWristAboveShoulder = 0.08f;
    [Range(0.08f, 0.55f)] [SerializeField] private float minWristDistance = 0.16f;
    [Range(0f, 0.40f)] [SerializeField] private float maxWristBelowNoseMargin = 0.24f;

    [Header("Dev Sim")]
    [SerializeField] private bool allowKeyboardFlapSim = false;

    [Header("Events")]
    public UnityEvent onStartPoseConfirmed;
    public event Action OnGameStartPose;
    public event Action<Stage> OnStageChanged;

    private const int NOSE = 0;
    private const int LEFT_SHOULDER = 11;
    private const int RIGHT_SHOULDER = 12;
    private const int LEFT_WRIST = 15;
    private const int RIGHT_WRIST = 16;

    private readonly object _lock = new object();
    private bool _hasPose;
    private DateTime _lastPoseTime = DateTime.MinValue;
    private Vector2 _nose, _ls, _rs, _lw, _rw;
    private bool _smoothInit;
    private Vector2 _sNose, _sLs, _sRs, _sLw, _sRw;

    private Stage _stage = Stage.WaitFlap;
    private int _stepsCompleted; // 0..6 (Terbang=1, Dive=2, Terbang=3, Dive=4, Terbang=5, Dive=6)
    private float _lastFlapTime = -999f;
    private float _diveTimer;
    private float _startPoseTimer;
    private float _animTimer;
    private int _animIndex;
    private bool _subscribed;

    public int TotalSteps => Mathf.Max(1, requiredCycles) * 2;
    public int StepsCompleted => _stepsCompleted;
    public Stage CurrentStage => _stage;

    private void Awake()
    {
        ResolveRefs();
        ResetFlow();
    }

    private void OnEnable()
    {
        ResolveRefs();
        Subscribe(true);
        if (_stage == Stage.Done) ResetFlow();
        else
        {
            UpdateGuideVisualState();
            RefreshUI(0f);
        }
    }

    private void OnDisable() => Subscribe(false);

    private void ResolveRefs()
    {
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
        if (gestureController == null) gestureController = FindFirstObjectByType<PoseGestureController>();
        if (poseRunner == null) poseRunner = FindFirstObjectByType<PoseLandmarkerRunner>();
        if (bird == null) bird = FindFirstObjectByType<BirdController>();
    }

    private void Subscribe(bool enable)
    {
        if (enable)
        {
            if (_subscribed) return;
            if (gestureController != null) gestureController.OnFlapDetected += HandleFlap;
            if (poseRunner != null) poseRunner.OnPoseDataReady += HandlePose;
            _subscribed = true;
        }
        else
        {
            if (!_subscribed) return;
            if (gestureController != null) gestureController.OnFlapDetected -= HandleFlap;
            if (poseRunner != null) poseRunner.OnPoseDataReady -= HandlePose;
            _subscribed = false;
        }
    }

    public void ResetFlow()
    {
        _stepsCompleted = 0;
        _diveTimer = 0f;
        _startPoseTimer = 0f;
        _animTimer = 0f;
        _animIndex = 0;
        _lastFlapTime = -999f;
        _smoothInit = false;

        _stage = Stage.WaitFlap;
        OnStageChanged?.Invoke(_stage);
        UpdateGuideVisualState();

        if (startButton != null) startButton.interactable = false;
        RefreshUI(0f);
    }

    public void StartGameManual()
    {
        if (_stage == Stage.Done) return;
        CompleteCalibration();
    }

    private void SetStage(Stage next)
    {
        if (_stage == next) return;
        _stage = next;
        _animTimer = 0f;
        _animIndex = 0;
        OnStageChanged?.Invoke(_stage);
        UpdateGuideVisualState();
    }

    private void HandleFlap()
    {
        if (!IsCalibrationActive() || _stage != Stage.WaitFlap) return;
        if (Time.unscaledTime - _lastFlapTime < flapCooldown) return;

        _lastFlapTime = Time.unscaledTime;
        _stepsCompleted = Mathf.Min(TotalSteps, _stepsCompleted + 1); // 1, 3, 5
        _diveTimer = 0f;

        if (bird != null) bird.TriggerFlapVisual();
        SetStage(Stage.WaitDive);
        RefreshUI(0f);
    }

    private void HandlePose(PoseLandmarkerResult result)
    {
        if (gestureController != null && (gestureController.IsDevMode || !gestureController.CameraControlEnabled))
            return;

        var lm = GetLandmarks(result);
        if (lm == null || lm.Count <= RIGHT_WRIST) return;

        Vector2 nose = new Vector2(GetFloat(lm[NOSE], "x"), GetFloat(lm[NOSE], "y"));
        Vector2 ls = new Vector2(GetFloat(lm[LEFT_SHOULDER], "x"), GetFloat(lm[LEFT_SHOULDER], "y"));
        Vector2 rs = new Vector2(GetFloat(lm[RIGHT_SHOULDER], "x"), GetFloat(lm[RIGHT_SHOULDER], "y"));
        Vector2 lw = new Vector2(GetFloat(lm[LEFT_WRIST], "x"), GetFloat(lm[LEFT_WRIST], "y"));
        Vector2 rw = new Vector2(GetFloat(lm[RIGHT_WRIST], "x"), GetFloat(lm[RIGHT_WRIST], "y"));

        lock (_lock)
        {
            _nose = nose; _ls = ls; _rs = rs; _lw = lw; _rw = rw;
            _hasPose = true;
            _lastPoseTime = DateTime.UtcNow;
        }
    }

    private void Update()
    {
        if (!_subscribed) Subscribe(true);
        if (!IsCalibrationActive() || _stage == Stage.Done) return;

        if (allowKeyboardFlapSim && _stage == Stage.WaitFlap && Input.GetKeyDown(KeyCode.W))
            HandleFlap();

        UpdateGuideAnimation();

        if (_stage == Stage.WaitFlap) return;

        bool fresh;
        Vector2 nose, ls, rs, lw, rw;
        lock (_lock)
        {
            fresh = _hasPose && (DateTime.UtcNow - _lastPoseTime).TotalSeconds <= 0.85;
            nose = _nose; ls = _ls; rs = _rs; lw = _lw; rw = _rw;
        }
        if (!fresh) return;

        if (!_smoothInit)
        {
            _sNose = nose; _sLs = ls; _sRs = rs; _sLw = lw; _sRw = rw;
            _smoothInit = true;
        }
        else
        {
            _sNose = Vector2.Lerp(_sNose, nose, emaAlpha);
            _sLs = Vector2.Lerp(_sLs, ls, emaAlpha);
            _sRs = Vector2.Lerp(_sRs, rs, emaAlpha);
            _sLw = Vector2.Lerp(_sLw, lw, emaAlpha);
            _sRw = Vector2.Lerp(_sRw, rw, emaAlpha);
        }

        if (_stage == Stage.WaitDive)
        {
            float shoulderW = Mathf.Max(0.08f, Vector2.Distance(_sLs, _sRs));
            float shoulderY = (_sLs.y + _sRs.y) * 0.5f;
            float wristY = (_sLw.y + _sRw.y) * 0.5f;
            float wristDist = Vector2.Distance(_sLw, _sRw);
            float relY = (wristY - shoulderY) / shoulderW;

            bool diveActive = (wristDist / shoulderW) <= diveMaxWristDistRatio &&
                              relY >= diveMinRelShoulderY &&
                              relY <= diveMaxRelShoulderY;

            float req = Mathf.Max(0.05f, diveHoldSeconds);
            if (diveActive)
            {
                _diveTimer += Time.unscaledDeltaTime;
                RefreshUI(Mathf.Clamp01(_diveTimer / req));

                if (_diveTimer >= req)
                {
                    _diveTimer = 0f;
                    _stepsCompleted = Mathf.Min(TotalSteps, _stepsCompleted + 1); // 2, 4, 6

                    if (_stepsCompleted >= TotalSteps)
                    {
                        if (startButton != null) startButton.interactable = true;
                        SetStage(Stage.WaitStartPose);
                    }
                    else
                    {
                        SetStage(Stage.WaitFlap);
                    }
                    RefreshUI(0f);
                }
            }
            else
            {
                _diveTimer = Mathf.Max(0f, _diveTimer - Time.unscaledDeltaTime * 1.25f);
                RefreshUI(Mathf.Clamp01(_diveTimer / req));
            }
            return;
        }

        if (_stage == Stage.WaitStartPose)
        {
            float wristDist = Vector2.Distance(_sLw, _sRw);
            bool wristsAbove = (_sLw.y < _sLs.y - minWristAboveShoulder) && (_sRw.y < _sRs.y - minWristAboveShoulder);
            bool notCrossed = wristDist >= minWristDistance;
            bool headOk = maxWristBelowNoseMargin <= 0f ||
                          (Mathf.Abs(_sLw.y - _sNose.y) <= maxWristBelowNoseMargin &&
                           Mathf.Abs(_sRw.y - _sNose.y) <= maxWristBelowNoseMargin);

            float req = Mathf.Max(0.05f, startPoseHoldSeconds);
            if (wristsAbove && notCrossed && headOk)
            {
                _startPoseTimer += Time.unscaledDeltaTime;
                RefreshUI(Mathf.Clamp01(_startPoseTimer / req));
                if (_startPoseTimer >= req) CompleteCalibration();
            }
            else
            {
                _startPoseTimer = Mathf.Max(0f, _startPoseTimer - Time.unscaledDeltaTime * 1.25f);
                RefreshUI(Mathf.Clamp01(_startPoseTimer / req));
            }
        }
    }

    private void UpdateGuideAnimation()
    {
        _animTimer += Time.unscaledDeltaTime;
        if (_animTimer < Mathf.Max(0.08f, frameInterval)) return;
        _animTimer = 0f;

        Sprite[] sprites = null;
        Image target = null;

        if (_stage == Stage.WaitFlap)
        {
            sprites = flapSprites;
            target = flapGuideImage;
        }
        else if (_stage == Stage.WaitDive)
        {
            sprites = diveSprites;
            target = diveGuideImage;
        }
        else if (_stage == Stage.WaitStartPose)
        {
            sprites = startPoseSprites;
            target = startPoseGuideImage;
        }

        if (sprites == null || sprites.Length == 0 || target == null) return;
        _animIndex = (_animIndex + 1) % sprites.Length;
        target.sprite = sprites[_animIndex];
    }

    private void UpdateGuideVisualState()
    {
        bool isFlap = _stage == Stage.WaitFlap;
        bool isDive = _stage == Stage.WaitDive;
        bool isStart = _stage == Stage.WaitStartPose;

        ApplyGuideVisibility(flapGuideImage, flapGuideGroup, flapSprites, isFlap);
        ApplyGuideVisibility(diveGuideImage, diveGuideGroup, diveSprites, isDive);
        ApplyGuideVisibility(startPoseGuideImage, startPoseGuideGroup, startPoseSprites, isStart);
    }

    private void ApplyGuideVisibility(Image img, CanvasGroup group, Sprite[] sprites, bool active)
    {
        if (group != null)
        {
            group.alpha = active ? 1f : 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
        }

        if (img != null)
        {
            img.enabled = active;
            img.color = active ? activeTint : inactiveTint;
            if (active && sprites != null && sprites.Length > 0)
                img.sprite = sprites[0];
        }
    }

    private void CompleteCalibration()
    {
        if (_stage == Stage.Done) return;
        SetStage(Stage.Done);
        RefreshUI(1f);

        OnGameStartPose?.Invoke();
        onStartPoseConfirmed?.Invoke();

        if (calibrationPanel != null) calibrationPanel.SetActive(false);
        if (gameManager != null && gameManager.CurrentState == GameManager.GameState.Calibration)
            gameManager.FinishCalibration();
    }

    private bool IsCalibrationActive()
    {
        if (gameManager != null && gameManager.CurrentState != GameManager.GameState.Calibration) return false;
        if (calibrationPanel != null && !calibrationPanel.activeSelf) return false;
        return true;
    }

    private void RefreshUI(float progress01)
    {
        int total = TotalSteps;
        float clamped = Mathf.Clamp01(progress01);

        if (counterText != null)
            counterText.text = $"Calibration : {_stepsCompleted}/{total}";

        if (statusText != null)
        {
            statusText.text = _stage switch
            {
                Stage.WaitFlap => $"Fly Pose ({_stepsCompleted + 1}/{total})",
                Stage.WaitDive => $"Dive Pose ({_stepsCompleted + 1}/{total}) - Hold {Mathf.RoundToInt(clamped * 100f)}%",
                Stage.WaitStartPose => "Complete! Start Pose To Play",
                Stage.Done => "Complete!",
                _ => string.Empty
            };
        }
    }

    private float GetFloat(object target, string propName)
    {
        if (target == null) return 0f;
        var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.IgnoreCase;
        var prop = target.GetType().GetProperty(propName, flags);
        if (prop != null) return Convert.ToSingle(prop.GetValue(target));
        var field = target.GetType().GetField(propName, flags);
        return field != null ? Convert.ToSingle(field.GetValue(target)) : 0f;
    }

    private IList GetLandmarks(PoseLandmarkerResult r)
    {
        var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.IgnoreCase;
        object poseListObj = r.GetType().GetProperty("poseLandmarks", flags)?.GetValue(r)
                             ?? r.GetType().GetField("poseLandmarks", flags)?.GetValue(r);
        if (!(poseListObj is IList list) || list.Count == 0) return null;
        var pose = list[0];
        if (pose == null) return null;
        return (pose.GetType().GetProperty("landmarks", flags)?.GetValue(pose)
                ?? pose.GetType().GetField("landmarks", flags)?.GetValue(pose)) as IList;
    }
}