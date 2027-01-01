using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Mediapipe.Tasks.Vision.PoseLandmarker;
using Mediapipe.Unity.Sample.PoseLandmarkDetection;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public sealed class CalibrationMediaPipeRigView : MonoBehaviour
{
    [Header("Data & State")]
    [SerializeField] private PoseLandmarkerRunner poseRunner;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private RawImage _screen;
    [SerializeField] private float staleSeconds = 0.6f;

    [Header("Orientation")]
    [SerializeField] private bool mirrorX = true;
    [SerializeField] private bool flipY = true;

    [Header("Annotation Style (Mirip MultiPoseLandmarkListWithMaskAnnotation)")]
    [SerializeField] private Color _leftLandmarkColor = Color.green;
    [SerializeField] private Color _rightLandmarkColor = Color.green;
    [SerializeField] private Color _centerLandmarkColor = Color.cyan;
    [SerializeField] private float _landmarkRadius = 15.0f;
    [SerializeField] private Color _connectionColor = Color.white;
    [SerializeField, Range(0f, 1f)] private float _connectionWidth = 0.35f;
    [SerializeField] private float maxLineThickness = 12f;

    // Landmark MediaPipe Pose: 0=nose, 11/13/15=left, 12/14/16=right
    private static readonly int[] LandmarkIds = { 0, 11, 12, 13, 14, 15, 16 };
    private static readonly (int a, int b)[] Connections =
    {
        (11, 12),
        (11, 13), (13, 15),
        (12, 14), (14, 16),
        (0, 11), (0, 12)
    };

    private readonly object _lock = new object();
    private readonly Dictionary<int, Vector2> _landmarks = new Dictionary<int, Vector2>();
    private bool _hasPose;
    private DateTime _lastPoseTime = DateTime.MinValue;

    private readonly List<Image> _connectionImages = new List<Image>();
    private readonly Dictionary<int, Image> _landmarkImages = new Dictionary<int, Image>();
    private RectTransform _rt;
    private bool _built;

    private void Awake()
    {
        _rt = GetComponent<RectTransform>();
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
        BuildPool();
        ApplyStyles();
    }

    private void OnEnable()
    {
        if (poseRunner == null) poseRunner = FindFirstObjectByType<PoseLandmarkerRunner>();
        if (poseRunner != null)
        {
            poseRunner.OnPoseDataReady -= HandlePose;
            poseRunner.OnPoseDataReady += HandlePose;
        }
        ApplyStyles();
    }

    private void OnDisable()
    {
        if (poseRunner != null)
            poseRunner.OnPoseDataReady -= HandlePose;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (!Application.isPlaying) return;
        ApplyStyles();
    }
#endif

    public void SetLeftLandmarkColor(Color color) { _leftLandmarkColor = color; ApplyStyles(); }
    public void SetRightLandmarkColor(Color color) { _rightLandmarkColor = color; ApplyStyles(); }
    public void SetLandmarkRadius(float radius) { _landmarkRadius = Mathf.Max(2f, radius); ApplyStyles(); }
    public void SetConnectionColor(Color color) { _connectionColor = color; ApplyStyles(); }
    public void SetConnectionWidth(float width01) { _connectionWidth = Mathf.Clamp01(width01); ApplyStyles(); }

    private void BuildPool()
    {
        if (_built) return;
        _built = true;

        for (int i = 0; i < Connections.Length; i++)
            _connectionImages.Add(CreateUiImage($"Conn_{Connections[i].a}_{Connections[i].b}"));

        foreach (int id in LandmarkIds)
            _landmarkImages[id] = CreateUiImage($"Landmark_{id}");
    }

    private Image CreateUiImage(string objName)
    {
        var go = new GameObject(objName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);

        var img = go.GetComponent<Image>();
        img.raycastTarget = false;

        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        go.SetActive(false);
        return img;
    }

    private void ApplyStyles()
    {
        if (!_built) return;

        float thickness = Mathf.Lerp(1.5f, maxLineThickness, _connectionWidth);
        foreach (var img in _connectionImages)
        {
            if (img == null) continue;
            img.color = _connectionColor;
            var sd = img.rectTransform.sizeDelta;
            sd.y = thickness;
            img.rectTransform.sizeDelta = sd;
        }

        foreach (var kv in _landmarkImages)
        {
            int id = kv.Key;
            Image img = kv.Value;
            if (img == null) continue;

            if (id == 0) img.color = _centerLandmarkColor;
            else if (id % 2 == 1) img.color = _leftLandmarkColor; // 11, 13, 15
            else img.color = _rightLandmarkColor;                  // 12, 14, 16

            img.rectTransform.sizeDelta = new Vector2(_landmarkRadius, _landmarkRadius);
        }
    }

    private void HandlePose(PoseLandmarkerResult result)
    {
        var lm = GetLandmarks(result);
        if (lm == null || lm.Count <= 16) return;

        lock (_lock)
        {
            _landmarks.Clear();
            foreach (int id in LandmarkIds)
            {
                float x = GetFloat(lm[id], "x");
                float y = GetFloat(lm[id], "y");
                _landmarks[id] = new Vector2(x, y);
            }
            _hasPose = true;
            _lastPoseTime = DateTime.UtcNow;
        }
    }

    private void Update()
    {
        if (gameManager != null && gameManager.CurrentState != GameManager.GameState.Calibration)
        {
            HideAll();
            return;
        }

        Dictionary<int, Vector2> snap = null;
        bool fresh = false;
        lock (_lock)
        {
            fresh = _hasPose && (DateTime.UtcNow - _lastPoseTime).TotalSeconds <= staleSeconds;
            if (fresh) snap = new Dictionary<int, Vector2>(_landmarks);
        }

        if (!fresh || snap == null)
        {
            HideAll();
            return;
        }

        Rect rect = (_screen != null ? _screen.rectTransform : _rt).rect;
        Rect uv = _screen != null ? _screen.uvRect : new Rect(0f, 0f, 1f, 1f);
        float thickness = Mathf.Lerp(1.5f, maxLineThickness, _connectionWidth);

        for (int i = 0; i < Connections.Length; i++)
        {
            var (a, b) = Connections[i];
            Image img = _connectionImages[i];
            if (snap.TryGetValue(a, out var pa) && snap.TryGetValue(b, out var pb))
                PositionConnection(img, NormToRect(pa, rect, uv), NormToRect(pb, rect, uv), thickness);
            else
                img.gameObject.SetActive(false);
        }

        foreach (int id in LandmarkIds)
        {
            Image img = _landmarkImages[id];
            if (snap.TryGetValue(id, out var p))
            {
                img.rectTransform.anchoredPosition = NormToRect(p, rect, uv);
                img.rectTransform.sizeDelta = new Vector2(_landmarkRadius, _landmarkRadius);
                img.gameObject.SetActive(true);
            }
            else
                img.gameObject.SetActive(false);
        }
    }

    private Vector2 NormToRect(Vector2 norm, Rect rect, Rect uv)
    {
        float nx = mirrorX ? (1f - norm.x) : norm.x;
        float ny = flipY ? (1f - norm.y) : norm.y;
        float ux = uv.x + nx * uv.width;
        float uy = uv.y + ny * uv.height;
        return new Vector2(
            Mathf.Lerp(rect.xMin, rect.xMax, ux),
            Mathf.Lerp(rect.yMin, rect.yMax, uy)
        );
    }

    private void PositionConnection(Image img, Vector2 a, Vector2 b, float thickness)
    {
        img.gameObject.SetActive(true);
        Vector2 dir = b - a;
        var rt = img.rectTransform;
        rt.anchoredPosition = (a + b) * 0.5f;
        rt.sizeDelta = new Vector2(Mathf.Max(1f, dir.magnitude), thickness);
        rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
    }

    private void HideAll()
    {
        foreach (var img in _connectionImages)
            if (img != null && img.gameObject.activeSelf) img.gameObject.SetActive(false);

        foreach (var kv in _landmarkImages)
            if (kv.Value != null && kv.Value.gameObject.activeSelf) kv.Value.gameObject.SetActive(false);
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