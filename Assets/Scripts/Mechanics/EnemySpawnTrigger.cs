using System.Collections;
using UnityEngine;

public class EnemySpawnTrigger : MonoBehaviour
{
    [Header("Enemy")]
    [SerializeField] private GameObject enemyPrefab;
    [Tooltip("Kosongkan = spawn otomatis di depan bird (kanan layar) pada Y trigger")]
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private float spawnAheadDistance = 14f;

    [Header("Kecepatan Enemy (acak per spawn)")]
    [SerializeField] private float speedMin = 4f;
    [SerializeField] private float speedMax = 6f;

    [Header("Parent Spawn")]
    [Tooltip("Kosongkan = auto-cari WorldScroller. Isi manual (drag objek World) kalau auto-gagal.")]
    [SerializeField] private Transform spawnParent;

    [Header("Aturan Spawn")]
    [SerializeField] private float delay = 0.3f;
    [SerializeField] private int count = 1;
    [SerializeField] private float interval = 1.2f;
    [SerializeField] private float yOffsetRandom = 0f;
    [SerializeField] private bool spawnOnce = true;
    public static event System.Action OnSpawned;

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

        // Resolve parent: override manual -> cache -> cari ulang (lazy, anti-null)
        Transform parent = spawnParent;
        if (parent == null && _world != null) parent = _world.transform;
        if (parent == null)
        {
            var ws = FindFirstObjectByType<WorldScroller>();
            if (ws != null)
            {
                _world = ws;
                parent = ws.transform;
            }
        }

        Vector3 pos;
        if (spawnPoint != null) pos = spawnPoint.position;
        else
        {
            var bird = FindFirstObjectByType<BirdController>();
            float x = (bird != null ? bird.transform.position.x : 0f) + spawnAheadDistance;
            float y = transform.position.y + Random.Range(-yOffsetRandom, yOffsetRandom);
            pos = new Vector3(x, y, 0f);
        }

        var go = Instantiate(enemyPrefab, pos, Quaternion.identity);
        if (parent != null)
        {
            go.transform.SetParent(parent, true);   // true = posisi dunia tetap presisi
        }
        else
        {
            Debug.LogWarning("[EnemySpawn] PARENT TIDAK KETEMU - spawn jatuh ke scene root!");
        }

        OnSpawned?.Invoke();

        Debug.Log($"[EnemySpawn] parent = {(go.transform.parent != null ? go.transform.parent.name : "SCENE ROOT!")}");

        var ec = go.GetComponent<EnemyController>();
        if (ec != null) ec.SetSpeed(Random.Range(speedMin, speedMax));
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