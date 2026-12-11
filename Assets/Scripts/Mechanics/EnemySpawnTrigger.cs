using System.Collections;
using UnityEngine;

public class EnemySpawnTrigger : MonoBehaviour
{
    [Header("Enemy")]
    [SerializeField] private GameObject enemyPrefab;
    [Tooltip("Kosongkan = spawn otomatis di depan bird (kanan layar) pada Y trigger")]
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private float spawnAheadDistance = 14f;

    [Header("Aturan Spawn")]
    [SerializeField] private float delay = 0.3f;
    [SerializeField] private int count = 1;
    [SerializeField] private float interval = 1.2f;
    [SerializeField] private float yOffsetRandom = 0f;
    [SerializeField] private bool spawnOnce = true;

    private bool _triggered;
    private GameManager _gameManager;
    private WorldScroller _world;

    private void Awake()
    {
        _gameManager = FindFirstObjectByType<GameManager>();
        _world = FindFirstObjectByType<WorldScroller>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (spawnOnce && _triggered) return;
        if (other.GetComponent<BirdController>() == null) return;
        // Jangan konsumsi trigger saat countdown/pause -> bisa aktif nanti saat Playing
        if (_gameManager != null && _gameManager.CurrentState != GameManager.GameState.Playing) return;

        _triggered = true;
        StartCoroutine(SpawnRoutine());
    }

    private IEnumerator SpawnRoutine()
    {
        for (int i = 0; i < count; i++)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            SpawnOne();
            if (i < count - 1) yield return new WaitForSeconds(interval);
        }
    }

    private void SpawnOne()
    {
        if (enemyPrefab == null)
        {
            Debug.LogWarning("[EnemySpawnTrigger] enemyPrefab belum diisi!");
            return;
        }

        Vector3 pos;
        if (spawnPoint != null)
        {
            pos = spawnPoint.position;
        }
        else
        {
            var bird = FindFirstObjectByType<BirdController>();
            float x = (bird != null ? bird.transform.position.x : 0f) + spawnAheadDistance;
            float y = transform.position.y + Random.Range(-yOffsetRandom, yOffsetRandom);
            pos = new Vector3(x, y, 0f);
        }

        Transform parent = _world != null ? _world.transform : null;
        Instantiate(enemyPrefab, pos, Quaternion.identity, parent);
    }

    // Zona trigger terlihat merah transparan di Scene view biar gampang layout
    private void OnDrawGizmos()
    {
        var box = GetComponent<BoxCollider2D>();
        if (box == null) return;
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.25f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(box.offset, box.size);
        Gizmos.matrix = Matrix4x4.identity;
    }
}