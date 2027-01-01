using System;
using System.Collections;
using System.Reflection;
using Mediapipe.Tasks.Vision.PoseLandmarker;
using Mediapipe.Unity.Sample.PoseLandmarkDetection;
using UnityEngine;

[DefaultExecutionOrder(-50)]
public class PoseGestureController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PoseLandmarkerRunner poseRunner;
    [SerializeField] private BirdController bird;

    [Header("🛠️ Developer Tools (Bypass Webcam)")]
    [Tooltip("Centang ini untuk memulai game tanpa webcam (mode keyboard W/S). Mencegah auto-pause.")]
    [SerializeField] private bool developerMode = false;
    [Tooltip("Tombol untuk toggle Developer Mode saat runtime")]
    [SerializeField] private KeyCode devModeToggleKey = KeyCode.F3;

    [Header("Developer Debug (Manual Toggle)")]
    [Tooltip("OFF = kamera diabaikan untuk debugging; keyboard W/S tetap jalan")]
    [SerializeField] private bool cameraControlEnabled = true;
    [SerializeField] private bool allowDebugToggleKey = true;
    [SerializeField] private KeyCode debugToggleKey = KeyCode.F2;

    [Header("Tracking")]
    [Tooltip("Detik tanpa pose baru sebelum dianggap tracking lost")]
    [Range(0.2f, 2f)] [SerializeField] private float trackingLostDelay = 0.5f;

    [Header("1. Pose Silang (Turun / Dive) - Lebih Presisi")]
    [Range(0.05f, 0.35f)] [SerializeField] private float crossMaxDistance = 0.16f;
    [Range(-0.15f, 0.35f)] [SerializeField] private float crossMinWristRelShoulderY = -0.05f;
    [Range(0.05f, 0.45f)]  [SerializeField] private float crossMaxWristRelShoulderY = 0.25f;
    [Range(0f, 0.3f)]      [SerializeField] private float crossConfirmDelay = 0.08f;
    public event System.Action OnFlapDetected;

    [Header("2. Pose Mengepak (Naik / Flap) - Ayunan Atas ke Bawah")]
    [Range(0.01f, 0.35f)]  [SerializeField] private float flapDownDeltaThreshold = 0.06f;
    [Range(0.10f, 0.80f)]  [SerializeField] private float minFlapSwingRange = 0.12f;
    [Range(0.10f, 0.80f)]  [SerializeField] private float upperZoneMaxY = 0.48f;
    [SerializeField] private float flapCooldown = 0.55f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    // ===== API untuk sistem lain (TrackingMonitor & Calibration) =====
    public bool IsDiveActive => _diveActive;
    public bool CameraControlEnabled => cameraControlEnabled;
    public bool IsTrackingActive { get; private set; }   // pose masih segar?
    public bool HasEverTracked { get; private set; }     // kamera pernah mendeteksi?
    public bool IsDevMode => developerMode;              // Status Dev Mode

    private const int LEFT_SHOULDER = 11;
    private const int RIGHT_SHOULDER = 12;
    private const int LEFT_WRIST = 15;
    private const int RIGHT_WRIST = 16;

    private readonly object _lock = new object();
    private bool _hasPose = false;
    private DateTime _lastPoseTime = DateTime.MinValue;
    private float _lsX, _lsY, _rsX, _rsY;
    private float _lwX, _lwY, _rwX, _rwY;

    private float _prevAvgWristY = -1f;
    private float _upperZoneMinWristY = 999f;
    private bool _reachedUpperZone = false;
    private float _lastFlapTime = -999f;

    private float _crossTimer = 0f;
    private bool _diveActive = false;
    private bool _wasDiveActive = false;
    private bool _loggedFirstLandmark = false;
    private int _tick = 0;

    private void OnEnable()
    {
        if (poseRunner == null) poseRunner = FindFirstObjectByType<PoseLandmarkerRunner>();
        if (bird == null) bird = FindFirstObjectByType<BirdController>();

        if (poseRunner != null)
        {
            poseRunner.OnPoseDataReady -= HandlePose;
            poseRunner.OnPoseDataReady += HandlePose;
        }
    }

    private void OnDisable()
    {
        if (poseRunner != null)
        {
            poseRunner.OnPoseDataReady -= HandlePose;
        }
    }

    private void Start()
    {
        if (developerMode)
        {
            cameraControlEnabled = false;
            SetMediaPipeActive(false);
            Debug.Log("🛠️ [DEV MODE] Aktif sejak start! Webcam diabaikan. Gunakan W/S untuk terbang. Auto-pause dimatikan.");
        }
        else
        {
            SetMediaPipeActive(true);
            Debug.Log($"[INIT] Bird: {bird != null} | PoseRunner: {poseRunner != null} | Camera: {cameraControlEnabled}");
        }
    }

    private void HandlePose(PoseLandmarkerResult result)
    {
        if (developerMode) return;

        try
        {
            var lm = GetLandmarks(result);
            if (lm == null || lm.Count <= RIGHT_WRIST) return;

            float lsX = GetFloat(lm[LEFT_SHOULDER], "x");
            float lsY = GetFloat(lm[LEFT_SHOULDER], "y");
            float rsX = GetFloat(lm[RIGHT_SHOULDER], "x");
            float rsY = GetFloat(lm[RIGHT_SHOULDER], "y");

            float lwX = GetFloat(lm[LEFT_WRIST], "x");
            float lwY = GetFloat(lm[LEFT_WRIST], "y");
            float rwX = GetFloat(lm[RIGHT_WRIST], "x");
            float rwY = GetFloat(lm[RIGHT_WRIST], "y");

            lock (_lock)
            {
                _lsX = lsX; _lsY = lsY;
                _rsX = rsX; _rsY = rsY;
                _lwX = lwX; _lwY = lwY;
                _rwX = rwX; _rwY = rwY;
                _hasPose = true;
                _lastPoseTime = DateTime.UtcNow;
            }
        }
        catch (Exception ex)
        {
            if (showDebugLogs) Debug.LogWarning($"[HandlePose Error] {ex.Message}");
        }
    }

    private void Update()
    {
        _tick++;

        if (Input.GetKeyDown(devModeToggleKey))
        {
            developerMode = !developerMode;
            if (developerMode)
            {
                cameraControlEnabled = false;
                SetMediaPipeActive(false);
                Debug.Log("🛠️ [DEV MODE ON] Webcam bypassed. Use W/S to fly. Auto-pause disabled.");
            }
            else
            {
                cameraControlEnabled = true;
                SetMediaPipeActive(true);
                Debug.Log("🎥 [DEV MODE OFF] Webcam tracking restored.");
            }
        }

        if (!developerMode && allowDebugToggleKey && Input.GetKeyDown(debugToggleKey))
        {
            cameraControlEnabled = !cameraControlEnabled;
            Debug.Log(cameraControlEnabled
                ? "🎥 [DEV] Kamera ON - kontrol pose aktif"
                : "⌨️ [DEV] Kamera OFF - mode keyboard (W/S) untuk debugging");
        }

        bool poseFresh;
        float lsX, lsY, rsX, rsY, lwX, lwY, rwX, rwY;

        lock (_lock)
        {
            double age = (DateTime.UtcNow - _lastPoseTime).TotalSeconds;
            poseFresh = _hasPose && age < trackingLostDelay;
            lsX = _lsX; lsY = _lsY;
            rsX = _rsX; rsY = _rsY;
            lwX = _lwX; lwY = _lwY;
            rwX = _rwX; rwY = _rwY;
        }

        if (_hasPose) HasEverTracked = true;
        IsTrackingActive = developerMode ? true : poseFresh;

        if (!cameraControlEnabled || !poseFresh)
        {
            _diveActive = false;
            _crossTimer = 0f;
            if (bird != null) bird.SetPoseDive(false);
            _prevAvgWristY = -1f;
            _reachedUpperZone = false;
            _upperZoneMinWristY = 999f;
            return;
        }

        if (Time.timeScale <= 0f) return;
        if (bird == null) return;

        if (!_loggedFirstLandmark)
        {
            _loggedFirstLandmark = true;
            Debug.Log($"[POSE OK] Landmark aktif! lw=({lwX:F2},{lwY:F2}) rw=({rwX:F2},{rwY:F2})");
        }

        float avgShoulderY = (lsY + rsY) * 0.5f;
        float avgWristY = (lwY + rwY) * 0.5f;
        float wristDistance = Vector2.Distance(new Vector2(lwX, lwY), new Vector2(rwX, rwY));

        // 1. CEK POSE MENYILANG (DIVE) DENGAN KONFIRMASI WAKTU
        float wristRelShoulderY = avgWristY - avgShoulderY;
        bool rawCrossCandidate = (wristDistance <= crossMaxDistance) &&
                                 (wristRelShoulderY >= crossMinWristRelShoulderY) &&
                                 (wristRelShoulderY <= crossMaxWristRelShoulderY);

        if (rawCrossCandidate)
        {
            _crossTimer += Time.deltaTime;
            if (_crossTimer >= crossConfirmDelay)
            {
                _diveActive = true;
            }
        }
        else
        {
            _crossTimer = 0f;
            _diveActive = false;
        }

        if (_diveActive != _wasDiveActive)
        {
            _wasDiveActive = _diveActive;
            if (showDebugLogs)
                Debug.Log(_diveActive ? $"⬇️ DIVE AKTIF (dist={wristDistance:F2})" : "↩️ DIVE NONAKTIF");
        }

        bird.SetPoseDive(_diveActive);

        // 2. CEK POSE MENGEPAK DARI ATAS KE BAWAH (FLAP)
        if (_diveActive)
        {
            _reachedUpperZone = false;
            _upperZoneMinWristY = 999f;
            _prevAvgWristY = avgWristY;
            return;
        }

        // Di koordinat ternormalisasi MediaPipe, Y makin kecil = makin ke atas
        bool inUpperZone = (avgWristY <= upperZoneMaxY) && (avgWristY < avgShoulderY);
        if (inUpperZone)
        {
            _reachedUpperZone = true;
            if (avgWristY < _upperZoneMinWristY)
                _upperZoneMinWristY = avgWristY;
        }

        float downwardDelta = (_prevAvgWristY >= 0f) ? (avgWristY - _prevAvgWristY) : 0f;
        float swingRange = _reachedUpperZone ? (avgWristY - _upperZoneMinWristY) : 0f;

        bool swingingDown = _reachedUpperZone &&
                            swingRange >= minFlapSwingRange &&
                            downwardDelta >= flapDownDeltaThreshold;

        if (swingingDown && (Time.time - _lastFlapTime >= flapCooldown))
        {
            _lastFlapTime = Time.time;
            _reachedUpperZone = false;
            _upperZoneMinWristY = 999f;
            bird.Flap();
            OnFlapDetected?.Invoke();
            if (showDebugLogs)
                Debug.Log($"🦅 FLAP! range={swingRange:F2} | delta={downwardDelta:F3} | dist={wristDistance:F2}");
        }

        _prevAvgWristY = avgWristY;

        if (showDebugLogs && _tick % 120 == 0)
        {
            Debug.Log($"[LIVE] dist={wristDistance:F2} | relY={wristRelShoulderY:F2} | wristY={avgWristY:F2} | dive={_diveActive}");
        }
    }

    private float GetFloat(object target, string propName)
    {
        if (target == null) return 0f;
        var type = target.GetType();
        var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.IgnoreCase;

        var prop = type.GetProperty(propName, flags);
        if (prop != null)
        {
            object val = prop.GetValue(target);
            return val != null ? Convert.ToSingle(val) : 0f;
        }

        var field = type.GetField(propName, flags);
        if (field != null)
        {
            object val = field.GetValue(target);
            return val != null ? Convert.ToSingle(val) : 0f;
        }

        return 0f;
    }

    private object GetMemberValue(object target, params string[] names)
    {
        if (target == null) return null;
        var type = target.GetType();
        var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.IgnoreCase;

        foreach (var name in names)
        {
            var prop = type.GetProperty(name, flags);
            if (prop != null) return prop.GetValue(target);

            var field = type.GetField(name, flags);
            if (field != null) return field.GetValue(target);
        }
        return null;
    }

    private IList GetLandmarks(PoseLandmarkerResult r)
    {
        var poseListObj = GetMemberValue(r, "poseLandmarks", "Landmarks", "landmarks");
        var list = poseListObj as IList;
        if (list == null || list.Count == 0) return null;

        var pose = list[0];
        if (pose == null) return null;

        var lmObj = GetMemberValue(pose, "landmarks", "landmark", "Landmark", "normalizedLandmarks");
        return lmObj as IList;
    }

    private void SetMediaPipeActive(bool active)
    {
        foreach (var mb in Resources.FindObjectsOfTypeAll<MonoBehaviour>())
        {
            if (mb == null || !mb.gameObject.scene.isLoaded) continue;
            string tn = mb.GetType().Name;
            if (tn == "WebcamSource" || tn == "PoseLandmarkerRunner")
            {
                if (mb.enabled != active) mb.enabled = active;
            }
        }
    }
}