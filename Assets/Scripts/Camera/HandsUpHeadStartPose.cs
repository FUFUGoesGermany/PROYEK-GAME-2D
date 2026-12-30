using System;
using System.Collections;
using System.Reflection;
using Mediapipe.Tasks.Vision.PoseLandmarker;
using Mediapipe.Unity.Sample.PoseLandmarkDetection;
using UnityEngine;
using UnityEngine.Events;

public class HandsUpHeadStartPose : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PoseGestureController gestureController;
    [SerializeField] private PoseLandmarkerRunner poseRunner;

    [Header("Gate State")]
    [SerializeField] private bool armedAfterCalibration = false;
    [SerializeField] private float holdDurationToStart = 0.6f;

    [Header("Pose Thresholds (Normalized 0..1)")]
    // Minimal selisih Y pergelangan tangan lebih tinggi dari bahu
    [Range(0.05f, 0.35f)] [SerializeField] private float minWristAboveShoulder = 0.14f;
    // Jarak minimal antar pergelangan tangan agar tidak tertukar pose silang
    [Range(0.12f, 0.50f)] [SerializeField] private float minWristDistance = 0.22f;
    // Rasio lebar siku terhadap lebar bahu (menjaga siku terbuka seperti di gambar)
    [Range(0.8f, 1.8f)] [SerializeField] private float minElbowToShoulderRatio = 1.05f;
    // Toleransi tinggi pergelangan tangan terhadap hidung/mata (opsional, 0 = nonaktif)
    [Range(0f, 0.25f)] [SerializeField] private float maxWristBelowNoseMargin = 0.12f;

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

    private float _holdTimer;
    private bool _started;

    private void OnEnable()
    {
        if (gestureController == null) gestureController = FindFirstObjectByType<PoseGestureController>();
        if (poseRunner == null) poseRunner = FindFirstObjectByType<PoseLandmarkerRunner>();

        if (poseRunner != null)
        {
            poseRunner.OnPoseDataReady -= HandlePose;
            poseRunner.OnPoseDataReady += HandlePose;
        }
    }

    private void OnDisable()
    {
        if (poseRunner != null)
            poseRunner.OnPoseDataReady -= HandlePose;
    }

    // Panggil saat kalibrasi selesai
    public void ArmStartPose()
    {
        _started = false;
        _holdTimer = 0f;
        armedAfterCalibration = true;
    }

    public void ResetGate()
    {
        _started = false;
        _holdTimer = 0f;
        armedAfterCalibration = false;
    }

    private void HandlePose(PoseLandmarkerResult result)
    {
        if (!armedAfterCalibration || _started) return;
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
        if (!armedAfterCalibration || _started) return;
        if (gestureController != null && !gestureController.IsTrackingActive)
        {
            _holdTimer = 0f;
            return;
        }

        bool fresh;
        Vector2 nose, ls, rs, le, re, lw, rw;
        lock (_lock)
        {
            fresh = _hasPose && (DateTime.UtcNow - _lastPoseTime).TotalSeconds < 0.5;
            nose = _nose; ls = _lShoulder; rs = _rShoulder;
            le = _lElbow; re = _rElbow; lw = _lWrist; rw = _rWrist;
        }

        if (!fresh)
        {
            _holdTimer = 0f;
            return;
        }

        float shoulderAvgY = (ls.y + rs.y) * 0.5f;
        float shoulderWidth = Mathf.Max(0.05f, Vector2.Distance(ls, rs));
        float elbowWidth = Vector2.Distance(le, re);
        float wristDistance = Vector2.Distance(lw, rw);

        bool wristsAboveShoulder = (lw.y < ls.y - minWristAboveShoulder) && (rw.y < rs.y - minWristAboveShoulder);
        bool wristsNotCrossed = wristDistance >= minWristDistance;
        bool elbowsWide = (elbowWidth / shoulderWidth) >= minElbowToShoulderRatio;
        bool nearHeadHeight = maxWristBelowNoseMargin <= 0f ||
                              (Mathf.Abs(lw.y - nose.y) <= maxWristBelowNoseMargin &&
                               Mathf.Abs(rw.y - nose.y) <= maxWristBelowNoseMargin);

        bool matchesPose = wristsAboveShoulder && wristsNotCrossed && elbowsWide && nearHeadHeight;

        if (matchesPose)
        {
            _holdTimer += Time.unscaledDeltaTime;
            if (_holdTimer >= holdDurationToStart)
            {
                _started = true;
                armedAfterCalibration = false;
                OnGameStartPose?.Invoke();
                onStartPoseConfirmed?.Invoke();
            }
        }
        else
        {
            _holdTimer = Mathf.Max(0f, _holdTimer - Time.unscaledDeltaTime * 1.5f);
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