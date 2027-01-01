using System;
using System.Collections;
using System.Reflection;
using Mediapipe.Tasks.Vision.PoseLandmarker;
using Mediapipe.Unity.Sample.PoseLandmarkDetection;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class HandsUpHeadStartPose : MonoBehaviour
{
    private enum CalibrationStep
    {
        WaitFlap,
        WaitDive,
        WaitStartPose,
        Completed
    }

    [Header("References")]
    [SerializeField] private PoseGestureController gestureController;
    [SerializeField] private PoseLandmarkerRunner poseRunner;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private GameObject calibrationPanel;
    [SerializeField] private Button startButton;

    [Header("UI (Simpel: Flap dulu -> Dive -> Pose Start)")]
    [SerializeField] private bool updateUiDirectly = true;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private TextMeshProUGUI counterText;
    [SerializeField] private TextMeshProUGUI guideText;
    [SerializeField] private Image holdProgressFill;

    [Header("Calibration Sequence (Flap -> Dive x3)")]
    [SerializeField] private bool requireSequenceBeforeStartPose = true;
    [SerializeField] private int requiredCycles = 3;
    [SerializeField] private float stepCooldown = 0.40f;
    [SerializeField] private float diveHoldToPass = 0.35f;
    [Range(0.05f, 0.55f)] [SerializeField] private float diveMaxWristDistance = 0.26f;
    [Range(-0.25f, 0.40f)] [SerializeField] private float diveMinWristRelShoulderY = -0.10f;
    [Range(0.05f, 0.60f)] [SerializeField] private float diveMaxWristRelShoulderY = 0.45f;

    [Header("Gate State")]
    [SerializeField] private bool armedAfterCalibration = false;
    [SerializeField] private float holdDurationToStart = 0.45f;
    [SerializeField] private bool finishGameManagerOnConfirm = false;

    [Header("Start Pose Thresholds (Normalized 0..1)")]
    [Range(0.02f, 0.35f)] [SerializeField] private float minWristAboveShoulder = 0.08f;
    [Range(0.08f, 0.55f)] [SerializeField] private float minWristDistance = 0.16f;
    [Range(0.70f, 1.80f)] [SerializeField] private float minElbowToShoulderRatio = 0.90f;
    [Tooltip("0 = nonaktif. Batas toleransi jarak vertikal tangan ke hidung.")]
    [Range(0f, 0.40f)] [SerializeField] private float maxWristBelowNoseMargin = 0.24f;
    [SerializeField] private bool requireElbowsWide = false;

    [Header("Events")]
    public UnityEvent onStartPoseConfirmed;
    public event Action OnGameStartPose;

    private const int NOSE = 0;
    private const int LEFT_SHOULDER = 11;
    private const int RIGHT_SHOULDER = 12;
    private const int LEFT_ELBOW = 13;
    private const int RIGHT_ELBOW = 14;
    private const int LEFT_WRIST = 15;
    private const int RIGHT_WRIST = 16;

    private readonly object _lock = new object();
    private bool _hasPose;
    private DateTime _lastPoseTime = DateTime.MinValue;
    private Vector2 _nose, _lShoulder, _rShoulder, _lElbow, _rElbow, _lWrist, _rWrist;

    private CalibrationStep _step = CalibrationStep.WaitFlap;
    private int _completedCycles;
    private float _diveTimer;
    private float _lastStepTime = -999f;

    private float _holdTimer;
    private bool _started;
    private bool _subscribed;

    private void Awake()
    {
        ResolveRefs();
        ResetSequenceInternal(keepArmedIfBypass: false);
    }

    private void OnEnable()
    {
        ResolveRefs();
        Subscribe(true);

        if (_started || _step == CalibrationStep.Completed)
            ResetSequenceInternal(keepArmedIfBypass: false);
        else
            RefreshUI(0f);
    }

    private void OnDisable()
    {
        Subscribe(false);
    }

    private void ResolveRefs()
    {
        if (gestureController == null) gestureController = FindFirstObjectByType<PoseGestureController>();
        if (poseRunner == null) poseRunner = FindFirstObjectByType<PoseLandmarkerRunner>();
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
    }

    private void Subscribe(bool enable)
    {
        if (enable)
        {
            if (_subscribed) return;
            if (gestureController != null) gestureController.OnFlapDetected += HandleFlapDetected;
            if (poseRunner != null) poseRunner.OnPoseDataReady += HandlePose;
            _subscribed = true;
        }
        else
        {
            if (!_subscribed) return;
            if (gestureController != null) gestureController.OnFlapDetected -= HandleFlapDetected;
            if (poseRunner != null) poseRunner.OnPoseDataReady -= HandlePose;
            _subscribed = false;
        }
    }

    public void ArmStartPose()
    {
        _started = false;
        _holdTimer = 0f;
        _step = CalibrationStep.WaitStartPose;
        armedAfterCalibration = true;
        if (startButton != null) startButton.interactable = true;
        RefreshUI(0f);
    }

    public void ResetGate()
    {
        ResetSequenceInternal(keepArmedIfBypass: false);
    }

    // Fallback aman untuk tombol MULAI (OnClick)
    public void StartGameFromButton()
    {
        if (_started) return;
        CompleteAndStart();
    }

    private void ResetSequenceInternal(bool keepArmedIfBypass)
    {
        _started = false;
        _holdTimer = 0f;
        _diveTimer = 0f;
        _completedCycles = 0;
        _lastStepTime = -999f;

        if (!requireSequenceBeforeStartPose)
        {
            _step = CalibrationStep.WaitStartPose;
            armedAfterCalibration = keepArmedIfBypass || armedAfterCalibration;
            if (startButton != null) startButton.interactable = true;
        }
        else
        {
            _step = CalibrationStep.WaitFlap;
            armedAfterCalibration = false;
            if (startButton != null) startButton.interactable = false;
        }

        RefreshUI(0f);
    }

    private void HandleFlapDetected()
    {
        if (!IsInCalibrationPhase() || _started) return;
        if (!requireSequenceBeforeStartPose || _step != CalibrationStep.WaitFlap) return;
        if (Time.unscaledTime - _lastStepTime < stepCooldown) return;

        _lastStepTime = Time.unscaledTime;
        _diveTimer = 0f;
        _step = CalibrationStep.WaitDive;
        RefreshUI(0f);
    }

    private void HandlePose(PoseLandmarkerResult result)
    {
        if (_started) return;
        if (gestureController != null && (gestureController.IsDevMode || !gestureController.CameraControlEnabled)) return;

        var lm = GetLandmarks(result);
        if (lm == null || lm.Count <= RIGHT_WRIST) return;

        Vector2 nose = new Vector2(GetFloat(lm[NOSE], "x"), GetFloat(lm[NOSE], "y"));
        Vector2 ls = new Vector2(GetFloat(lm[LEFT_SHOULDER], "x"), GetFloat(lm[LEFT_SHOULDER], "y"));
        Vector2 rs = new Vector2(GetFloat(lm[RIGHT_SHOULDER], "x"), GetFloat(lm[RIGHT_SHOULDER], "y"));
        Vector2 le = new Vector2(GetFloat(lm[LEFT_ELBOW], "x"), GetFloat(lm[LEFT_ELBOW], "y"));
        Vector2 re = new Vector2(GetFloat(lm[RIGHT_ELBOW], "x"), GetFloat(lm[RIGHT_ELBOW], "y"));
        Vector2 lw = new Vector2(GetFloat(lm[LEFT_WRIST], "x"), GetFloat(lm[LEFT_WRIST], "y"));
        Vector2 rw = new Vector2(GetFloat(lm[RIGHT_WRIST], "x"), GetFloat(lm[RIGHT_WRIST], "y"));

        lock (_lock)
        {
            _nose = nose;
            _lShoulder = ls; _rShoulder = rs;
            _lElbow = le; _rElbow = re;
            _lWrist = lw; _rWrist = rw;
            _hasPose = true;
            _lastPoseTime = DateTime.UtcNow;
        }
    }

    private void Update()
    {
        if (!_subscribed) Subscribe(true);
        if (_started || !IsInCalibrationPhase()) return;

        bool fresh;
        Vector2 nose, ls, rs, le, re, lw, rw;
        lock (_lock)
        {
            fresh = _hasPose && (DateTime.UtcNow - _lastPoseTime).TotalSeconds < 0.85;
            nose = _nose; ls = _lShoulder; rs = _rShoulder;
            le = _lElbow; re = _rElbow; lw = _lWrist; rw = _rWrist;
        }

        if (!fresh)
        {
            _holdTimer = Mathf.Max(0f, _holdTimer - Time.unscaledDeltaTime * 0.5f);
            _diveTimer = Mathf.Max(0f, _diveTimer - Time.unscaledDeltaTime * 0.5f);
            RefreshUI(0f);
            return;
        }

        // Tahap 1: Dive setelah Flap
        if (requireSequenceBeforeStartPose && _step == CalibrationStep.WaitDive)
        {
            float shoulderAvgY = (ls.y + rs.y) * 0.5f;
            float wristAvgY = (lw.y + rw.y) * 0.5f;
            float wristDist = Vector2.Distance(lw, rw);
            float wristRelY = wristAvgY - shoulderAvgY;

            bool isDive = (wristDist <= diveMaxWristDistance) &&
                          (wristRelY >= diveMinWristRelShoulderY) &&
                          (wristRelY <= diveMaxWristRelShoulderY);

            float reqDive = Mathf.Max(0.05f, diveHoldToPass);
            if (isDive)
            {
                _diveTimer += Time.unscaledDeltaTime;
                if (_diveTimer >= reqDive)
                {
                    _diveTimer = 0f;
                    _lastStepTime = Time.unscaledTime;
                    _completedCycles++;

                    if (_completedCycles >= Mathf.Max(1, requiredCycles))
                    {
                        _step = CalibrationStep.WaitStartPose;
                        armedAfterCalibration = true;
                        if (startButton != null) startButton.interactable = true;
                    }
                    else
                    {
                        _step = CalibrationStep.WaitFlap;
                    }

                    RefreshUI(0f);
                }
                else
                {
                    RefreshUI(Mathf.Clamp01(_diveTimer / reqDive));
                }
            }
            else
            {
                _diveTimer = Mathf.Max(0f, _diveTimer - Time.unscaledDeltaTime * 1.25f);
                RefreshUI(Mathf.Clamp01(_diveTimer / reqDive));
            }
            return;
        }

        // Tahap 2: Pose Start (tangan di samping / atas bahu, tidak menyilang)
        if (!armedAfterCalibration || _step != CalibrationStep.WaitStartPose) return;

        float shoulderWidth = Mathf.Max(0.05f, Vector2.Distance(ls, rs));
        float elbowWidth = Vector2.Distance(le, re);
        float wristDistance = Vector2.Distance(lw, rw);

        bool wristsAboveShoulder = (lw.y < ls.y - minWristAboveShoulder) && (rw.y < rs.y - minWristAboveShoulder);
        bool wristsNotCrossed = wristDistance >= minWristDistance;
        bool elbowsOk = !requireElbowsWide || (elbowWidth / shoulderWidth) >= minElbowToShoulderRatio;
        bool headOk = maxWristBelowNoseMargin <= 0f ||
                      (Mathf.Abs(lw.y - nose.y) <= maxWristBelowNoseMargin &&
                       Mathf.Abs(rw.y - nose.y) <= maxWristBelowNoseMargin);

        float reqHold = Mathf.Max(0.05f, holdDurationToStart);
        if (wristsAboveShoulder && wristsNotCrossed && elbowsOk && headOk)
        {
            _holdTimer += Time.unscaledDeltaTime;
            RefreshUI(Mathf.Clamp01(_holdTimer / reqHold));
            if (_holdTimer >= reqHold)
            {
                CompleteAndStart();
            }
        }
        else
        {
            _holdTimer = Mathf.Max(0f, _holdTimer - Time.unscaledDeltaTime * 1.25f);
            RefreshUI(Mathf.Clamp01(_holdTimer / reqHold));
        }
    }

    private void CompleteAndStart()
    {
        if (_started) return;
        _started = true;
        armedAfterCalibration = false;
        _step = CalibrationStep.Completed;
        RefreshUI(1f);

        OnGameStartPose?.Invoke();
        onStartPoseConfirmed?.Invoke();

        if (finishGameManagerOnConfirm)
        {
            if (calibrationPanel != null) calibrationPanel.SetActive(false);
            if (gameManager != null && gameManager.CurrentState == GameManager.GameState.Calibration)
                gameManager.FinishCalibration();
        }
    }

    private bool IsInCalibrationPhase()
    {
        if (gameManager != null && gameManager.CurrentState != GameManager.GameState.Calibration)
            return false;
        if (calibrationPanel != null && !calibrationPanel.activeSelf)
            return false;
        return true;
    }

    private void RefreshUI(float progress01)
    {
        if (holdProgressFill != null)
            holdProgressFill.fillAmount = (_step == CalibrationStep.WaitDive || _step == CalibrationStep.WaitStartPose)
                ? Mathf.Clamp01(progress01)
                : 0f;

        if (!updateUiDirectly) return;

        int total = Mathf.Max(1, requiredCycles);
        if (counterText != null)
            counterText.text = $"Siklus: {_completedCycles}/{total}";

        if (guideText != null)
            guideText.text = "Flap dulu -> Dive";

        if (statusText != null)
        {
            statusText.text = _step switch
            {
                CalibrationStep.WaitFlap => "Flap dulu",
                CalibrationStep.WaitDive => "Sekarang Dive",
                CalibrationStep.WaitStartPose => "Pose Start (atau klik MULAI)",
                CalibrationStep.Completed => "Selesai",
                _ => string.Empty
            };
        }
    }

    private float GetFloat(object target, string propName)
    {
        if (target == null) return 0f;
        var type = target.GetType();
        var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.IgnoreCase;
        var prop = type.GetProperty(propName, flags);
        if (prop != null) return Convert.ToSingle(prop.GetValue(target));
        var field = type.GetField(propName, flags);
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