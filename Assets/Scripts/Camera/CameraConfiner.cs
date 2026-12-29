using UnityEngine;

[DefaultExecutionOrder(100)]
public class CameraConfiner : MonoBehaviour
{
    [Header("Batas per level (anak tiap root level)")]
    [Tooltip("Element 0 = kotak BG Level_1, element 1 = kotak BG Level_2, dst. Yang root-nya aktif yang dipakai")]
    [SerializeField] private BoxCollider2D[] boundsColliders;

    [Header("Kunci Horizontal")]
    [SerializeField] private bool lockX = true;

    [Header("Margin Aman")]
    [SerializeField] private float edgeMargin = 0.1f;
    [Tooltip("Lantai ortho: kamera tidak pernah zoom di bawah ini (anti-degenerasi)")]
    [SerializeField] private float minOrtho = 0.5f;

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

    public void SetXLocked(bool locked) => _xLocked = locked;

    private BoxCollider2D ActiveBounds()
    {
        if (boundsColliders == null) return null;
        for (int i = 0; i < boundsColliders.Length; i++)
        {
            var c = boundsColliders[i];
            if (c != null && c.gameObject.activeInHierarchy) return c;
        }
        return null;
    }

    private void LateUpdate()
    {
        if (_cam == null) return;

        // LANTAI ORTHO: apa pun yang terjadi, kamera tidak pernah degenerasi
        if (_cam.orthographicSize < minOrtho) _cam.orthographicSize = minOrtho;

        var col = ActiveBounds();
        bool valid = col != null && col.bounds.size.y > 0.01f && col.bounds.size.x > 0.01f;

        Vector3 pos = transform.position;

        // 1) ZOOM ke batas BG level yang AKTIF saja
        if (valid)
        {
            Bounds b = col.bounds;
            float maxOrthoH = b.size.y * 0.5f - edgeMargin;
            float maxOrthoW = (b.size.x * 0.5f - edgeMargin) / Mathf.Max(0.1f, _cam.aspect);
            float maxOrtho = Mathf.Max(minOrtho, Mathf.Min(maxOrthoH, maxOrthoW));
            if (_cam.orthographicSize > maxOrtho) _cam.orthographicSize = maxOrtho;
        }

        float halfH = _cam.orthographicSize;
        float halfW = halfH * _cam.aspect;

        // 2) X
        if (_xLocked)
        {
            pos.x = _homeX;
        }
        else if (valid)
        {
            Bounds b = col.bounds;
            float minX = b.min.x + halfW + edgeMargin;
            float maxX = b.max.x - halfW - edgeMargin;
            pos.x = (minX > maxX) ? b.center.x : Mathf.Clamp(pos.x, minX, maxX);
        }

        // 3) Y
        if (valid)
        {
            Bounds b = col.bounds;
            float minY = b.min.y + halfH + edgeMargin;
            float maxY = b.max.y - halfH - edgeMargin;
            pos.y = (minY > maxY) ? b.center.y : Mathf.Clamp(pos.y, minY, maxY);
        }

        transform.position = pos;
    }
}