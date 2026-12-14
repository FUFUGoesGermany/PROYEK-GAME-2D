using UnityEngine;

public class EnemyController : MonoBehaviour
{
    [Header("Movement Parameters")]
    [Tooltip("Kecepatan head-on musuh (relatif dunia; total layar = ini + scroll)")]
    [SerializeField] private float speed = 5f;
    [SerializeField] private float destroyMargin = 15f;

    [Header("Bob (rasa hidup, hanya sumbu Y)")]
    [SerializeField] private float bobAmplitude = 0.25f;
    [SerializeField] private float bobFrequency = 1.6f;
    [SerializeField] private float bobPhase = 0f;

    private Camera _cam;
    private GameManager _gameManager;
    private float _baseY;

    public void SetSpeed(float s) => speed = s;
    public void SetBobPhase(float p) => bobPhase = p;

    void Start()
    {
        _cam = Camera.main;
        _gameManager = FindFirstObjectByType<GameManager>();
        _baseY = transform.position.y;   // tinggi lahir = garis tengah bob
    }

    void Update()
    {
        if (_gameManager != null && _gameManager.CurrentState != GameManager.GameState.Playing) return;

        MoveEnemy();

        // Bob hanya menyentuh Y; X tetap milik MoveEnemy + scroll dunia
        float bob = Mathf.Sin(Time.time * bobFrequency * Mathf.PI * 2f + bobPhase) * bobAmplitude;
        transform.position = new Vector2(transform.position.x, _baseY + bob);

        CleanupIfOffscreen();
    }

    public void MoveEnemy()
    {
        transform.position = new Vector2(transform.position.x - speed * Time.deltaTime, transform.position.y);
    }

    private void CleanupIfOffscreen()
    {
        if (_cam == null) return;
        float leftEdge = _cam.transform.position.x - (_cam.orthographicSize * _cam.aspect);
        if (transform.position.x < leftEdge - destroyMargin) Destroy(gameObject);
    }
}