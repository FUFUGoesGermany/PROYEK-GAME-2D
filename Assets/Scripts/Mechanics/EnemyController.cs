using UnityEngine;

public class EnemyController : MonoBehaviour
{
    [Header("Movement Parameters")]
    [Tooltip("Kecepatan horizontal musuh (relatif terhadap dunia; total = ini + scroll dunia)")]
    [SerializeField] private float speed = 2f;
    [Tooltip("Jarak lewat tepi kiri layar sebelum musuh dihancurkan")]
    [SerializeField] private float destroyMargin = 15f;
    public void SetSpeed(float s) => speed = s;

    private Camera _cam;
    private GameManager _gameManager;

    void Start()
    {
        _cam = Camera.main;
        _gameManager = FindFirstObjectByType<GameManager>();
    }

    void Update()
    {
        // Beku saat tidak Playing (dead/levelcomplete/pause sudah di-handle timeScale)
        if (_gameManager != null && _gameManager.CurrentState != GameManager.GameState.Playing) return;

        MoveEnemy();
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
        if (transform.position.x < leftEdge - destroyMargin)
        {
            Destroy(gameObject);
        }
    }
}