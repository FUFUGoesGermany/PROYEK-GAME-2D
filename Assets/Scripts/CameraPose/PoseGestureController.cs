using System;
using System.Collections;
using System.Reflection;
using Mediapipe.Tasks.Vision.PoseLandmarker;
using Mediapipe.Unity.Sample.PoseLandmarkDetection;
using UnityEngine;

public class PoseGestureController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PoseLandmarkerRunner poseRunner;
    [SerializeField] private BirdController bird;

    [Header("1. Pose Silang (Turun / Dive) - Lebih Presisi")]
    [Tooltip("Jarak maks antar pergelangan tangan (makin kecil = makin ketat harus menyilang)")]
    [Range(0.05f, 0.35f)] [SerializeField] private float crossMaxDistance = 0.16f;
    [Tooltip("Batas selisih Y tangan terhadap bahu (negatif = agak di atas bahu, positif = di bawah bahu)")]
    [Range(-0.15f, 0.35f)] [SerializeField] private float crossMinWristRelShoulderY = -0.05f;
    [Range(0.05f, 0.45f)]  [SerializeField] private float crossMaxWristRelShoulderY = 0.25f;
    [Tooltip("Durasi pose silang harus bertahan (detik) sebelum Dive aktif (anti false-trigger)")]
    [Range(0f, 0.3f)]      [SerializeField] private float crossConfirmDelay = 0.08f;

    [Header("2. Pose Mengepak (Naik / Flap) - Ayunan Atas ke Bawah")]
    [Tooltip("Kecepatan gerak turun per frame (Y membesar saat turun) untuk memicu Flap")]
    [Range(0.008f, 0.15f)] [SerializeField] private float flapDownDeltaThreshold = 0.025f;
    [Tooltip("Batas posisi Y tangan (makin kecil = makin tinggi di layar) agar dianggap posisi atas/naik")]
    [Range(0.1f, 0.8f)]    [SerializeField] private float upperZoneMaxY = 0.55f;
    [SerializeField] private float flapCooldown = 0.22f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    private const int LEFT_SHOULDER = 11;
    private const int RIGHT_SHOULDER = 12;
    private const int LEFT_WRIST = 15;
    private const int RIGHT_WRIST = 16;

    private readonly object _lock = new object();
    private bool _hasPose = false;
    private float _lsX, _lsY, _rsX, _rsY;
    private float _lwX, _lwY, _rwX, _rwY;

    private float _prevAvgWristY = -1f;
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
        Debug.Log($"[INIT] Bird: {bird != null} | PoseRunner: {poseRunner != null}");
    }

    private void HandlePose(PoseLandmarkerResult result)
    {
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
        if (bird == null) return;

        bool hasPose;
        float lsX, lsY, rsX, rsY, lwX, lwY, rwX, rwY;

        lock (_lock)
        {
            hasPose = _hasPose;
            lsX = _lsX; lsY = _lsY;
            rsX = _rsX; rsY = _rsY;
            lwX = _lwX; lwY = _lwY;
            rwX = _rwX; rwY = _rwY;
        }

        if (!hasPose)
        {
            _diveActive = false;
            _crossTimer = 0f;
            bird.SetPoseDive(false);
            _prevAvgWristY = -1f;
            _reachedUpperZone = false;
            return;
        }

        if (!_loggedFirstLandmark)
        {
            _loggedFirstLandmark = true;
            Debug.Log($"[POSE OK] Landmark aktif! lw=({lwX:F2},{lwY:F2}) rw=({rwX:F2},{rwY:F2})");
        }

        float avgShoulderY = (lsY + rsY) * 0.5f;
        float avgWristY = (lwY + rwY) * 0.5f;
        float wristDistance = Vector2.Distance(new Vector2(lwX, lwY), new Vector2(rwX, rwY));

        // 1. CEK POSE MENYILANG (DIVE) DENGAN KONFIRMASI WAKTU
        float wristRelShoulderY = avgWristY - avgShoulderY; // positif = tangan di bawah bahu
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
        // Tandai kalau tangan sempat naik ke area atas (di MediaPipe Y makin kecil = makin tinggi)
        if (avgWristY <= upperZoneMaxY || avgWristY < avgShoulderY)
        {
            _reachedUpperZone = true;
        }

        float downwardDelta = (_prevAvgWristY >= 0f) ? (avgWristY - _prevAvgWristY) : 0f;

        // Terpicu saat mengayun turun (downwardDelta >= threshold), terutama setelah dari posisi atas
        bool swingingDown = (!_diveActive) &&
                            (downwardDelta >= flapDownDeltaThreshold) &&
                            (_reachedUpperZone || downwardDelta >= flapDownDeltaThreshold * 1.5f);

        if (swingingDown && (Time.time - _lastFlapTime >= flapCooldown))
        {
            _lastFlapTime = Time.time;
            _reachedUpperZone = false; // reset agar butuh naik lagi untuk ayunan kepak berikutnya
            bird.Flap();
            if (showDebugLogs)
                Debug.Log($"🦅 FLAP (ATAS->BAWAH)! downDelta={downwardDelta:F3} | dist={wristDistance:F2}");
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
}