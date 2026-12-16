using UnityEngine;

[DefaultExecutionOrder(100)]
public class CameraConfiner : MonoBehaviour
{
    [Header("Batas (kotak yang menutup BG level, anak objek World)")]
    [SerializeField] private BoxCollider2D boundsCollider;

    [Header("Kunci Horizontal")]
    [Tooltip("Kunci X ke posisi rumah saat gameplay (cutscene melepas sementara lewat SetXLocked)")]
    [SerializeField] private bool lockX = true;

    private Camera _cam;
    private float _homeX;
    private bool _xLocked;

    private void Awake()
    {
        _cam = GetComponent<Camera>();
        if (_cam == null) _cam = Camera.main;
        _homeX = transform.position.x;
        _xLocked = lockX;
    }

    // Dipakai CutsceneController: lepas kunci saat mengikuti Fufu, kunci lagi saat kamera pulang
    public void SetXLocked(bool locked) => _xLocked = locked;

    private void LateUpdate()
    {
        if (_cam == null) return;

        Vector3 pos = transform.position;
        Bounds b = boundsCollider != null ? boundsCollider.bounds : default;
        bool hasBounds = boundsCollider != null;

        // 1) Zoom: viewport tidak boleh lebih besar dari BG
        if (hasBounds)
        {
            float maxOrthoH = b.size.y * 0.5f;
            float maxOrthoW = (b.size.x * 0.5f) / Mathf.Max(0.1f, _cam.aspect);
            float maxOrtho = Mathf.Min(maxOrthoH, maxOrthoW);
            if (_cam.orthographicSize > maxOrtho) _cam.orthographicSize = maxOrtho;
        }

        float halfH = _cam.orthographicSize;
        float halfW = halfH * _cam.aspect;

        // 2) X: terkunci ke rumah ATAU diklam ke batas BG saat cutscene
        if (_xLocked)
        {
            pos.x = _homeX;
        }
        else if (hasBounds)
        {
            float minX = b.min.x + halfW;
            float maxX = b.max.x - halfW;
            pos.x = (minX > maxX) ? b.center.x : Mathf.Clamp(pos.x, minX, maxX);
        }

        // 3) Y: selalu di dalam BG
        if (hasBounds)
        {
            float minY = b.min.y + halfH;
            float maxY = b.max.y - halfH;
            pos.y = (minY > maxY) ? b.center.y : Mathf.Clamp(pos.y, minY, maxY);
        }

        transform.position = pos;
    }
}