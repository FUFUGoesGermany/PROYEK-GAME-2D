using UnityEngine;

public class ParallaxLayer : MonoBehaviour
{
    [Tooltip("0 = diam (langit), 1 = ikut kecepatan dunia, 0.15-0.3 = awan")]
    [Range(0f, 1.5f)] [SerializeField] private float factor = 0.5f;
    [SerializeField] private Transform worldScroller;

    private Vector3 _startPosition;
    private Vector3 _worldStart;

    private void Awake()
    {
        if (worldScroller == null)
        {
            var ws = FindFirstObjectByType<WorldScroller>();
            if (ws != null) worldScroller = ws.transform;
        }
        _startPosition = transform.position;
        if (worldScroller != null) _worldStart = worldScroller.position;
    }

    private void LateUpdate()
    {
        if (worldScroller == null) return;
        float distance = -(worldScroller.position.x - _worldStart.x); // dunia bergerak ke kiri
        transform.position = _startPosition + Vector3.left * (distance * factor);
    }
}