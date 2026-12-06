using UnityEngine;

public class FloatingObject : MonoBehaviour
{
    [Header("Bob (naik-turun)")]
    [SerializeField] private float amplitude = 0.25f;
    [SerializeField] private float frequency = 0.5f;
    [SerializeField] private float phase = 0f;

    [Header("Drift horizontal (opsional, untuk awan)")]
    [SerializeField] private float driftSpeed = 0f;
    [SerializeField] private float wrapX = 12f;

    private Vector3 _start;

    private void Awake() => _start = transform.position;

    private void Update()
    {
        float t = Time.time;
        Vector3 pos = _start;
        pos.y += Mathf.Sin(t * frequency * Mathf.PI * 2f + phase) * amplitude;

        if (Mathf.Abs(driftSpeed) > 0.0001f)
        {
            pos.x = _start.x + t * driftSpeed;
            if (pos.x >  wrapX) pos.x -= wrapX * 2f;
            if (pos.x < -wrapX) pos.x += wrapX * 2f;
        }

        transform.position = pos;
    }
}