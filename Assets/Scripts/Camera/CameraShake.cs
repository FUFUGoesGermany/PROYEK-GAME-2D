using UnityEngine;

// Jalan SETELAH CameraFollow (default) dan CameraConfiner (100)
[DefaultExecutionOrder(200)]
public class CameraShake : MonoBehaviour
{
    [Header("Shake Settings")]
    [SerializeField] private float shakeDuration = 0.25f;
    [SerializeField] private float shakeMagnitude = 0.15f;   // satuan world; 0.1 halus, 0.3 punchy

    private float _currentShake;
    private Vector3 _lastOffset;
    private Vector3 _expectedPos;
    private bool _hasExpected;
    private BirdController _bird;

    private void OnEnable()
    {
        if (_bird == null) _bird = FindFirstObjectByType<BirdController>();
        if (_bird != null) _bird.OnDamaged += TriggerShake;
    }

    private void OnDisable()
    {
        if (_bird != null) _bird.OnDamaged -= TriggerShake;
    }

    public void TriggerShake() => _currentShake = shakeDuration;

    private void LateUpdate()
    {
        Vector3 cur = transform.position;

        // Kalau posisi masih sama dengan yang kita tulis frame lalu,
        // berarti offset lama masih menempel -> bersihkan dulu.
        if (_hasExpected && cur == _expectedPos) cur -= _lastOffset;
        // Kalau berbeda, berarti Follow/Confiner/cutscene baru saja menulis -> base sudah bersih.

        Vector3 offset = Vector3.zero;
        if (_currentShake > 0f)
        {
            _currentShake -= Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(_currentShake / shakeDuration);   // meluruh halus
            offset = Random.insideUnitSphere * (shakeMagnitude * k);
            offset.z = 0f;
        }

        Vector3 finalPos = cur + offset;
        transform.position = finalPos;

        _lastOffset = offset;
        _expectedPos = finalPos;
        _hasExpected = true;
    }
}