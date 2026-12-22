using UnityEngine;

public class CloudDrift : MonoBehaviour
{
    [Tooltip("Kecepatan geser (unit/dtk). Kecil = lapisan jauh, besar = lapisan dekat")]
    [SerializeField] private float speed = 0.5f;
    [Tooltip("Lebar satu set awan = jarak wrap. Isi = lebar satu set sprite awanmu")]
    [SerializeField] private float wrapWidth = 20f;
    [SerializeField] private bool moveLeft = true;

    private Vector3 _start;
    private float _offset;

    private void Awake()
    {
        _start = transform.position;
    }

    private void Update()
    {
        _offset += speed * Time.deltaTime * (moveLeft ? -1f : 1f);

        // wrap mulus karena isi layer periodik (set awan diduplikat samping-samping)
        if (_offset <= -wrapWidth) _offset += wrapWidth;
        if (_offset >= wrapWidth) _offset -= wrapWidth;

        transform.position = _start + Vector3.right * _offset;
    }
}