using System.Collections;
using UnityEngine;

public class FallingZoneTrigger : MonoBehaviour
{
    [Header("Falling Objects (acak tiap spawn)")]
    [SerializeField] private GameObject[] fallingPrefabs;   // piring, mangkuk, gelas, mug
    [SerializeField] private float spawnY = 6f;             // mulai dari atas layar
    [Tooltip("Rentang titik jatuh di depan bird (unit)")]
    [SerializeField] private float aheadMin = 6f;
    [SerializeField] private float aheadMax = 14f;

    [Header("Parent Spawn")]
    [Tooltip("Kosongkan = auto-cari WorldScroller. Isi manual (drag objek World) kalau auto-gagal.")]
    [SerializeField] private Transform spawnParent;

    [Header("Aturan Spawn")]
    [SerializeField] private float interval = 1.1f;
    [SerializeField] private float intervalRandom = 0.4f;
    [Tooltip("True = spawn berhenti saat bird keluar zona (dapur selesai)")]
    [SerializeField] private bool stopOnExit = true;
    [Tooltip("True = zona hanya bisa aktif sekali seumur level")]
    [SerializeField] private bool spawnOnceZone = false;

    private bool _inside;
    private bool _used;
    private Coroutine _routine;
    private WorldScroller _world;
    private GameManager _gameManager;

    private void Awake()
    {
        _world = FindFirstObjectByType<WorldScroller>();
        _gameManager = FindFirstObjectByType<GameManager>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<BirdController>() == null) return;
        if (spawnOnceZone && _used) return;
        _inside = true;
        _used = true;
        if (_routine == null) _routine = StartCoroutine(SpawnLoop());
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponent<BirdController>() == null) return;
        _inside = false;
        if (stopOnExit && _routine != null)
        {
            StopCoroutine(_routine);
            _routine = null;
        }
    }

    private IEnumerator SpawnLoop()
    {
        while (true)
        {
            // hanya spawn saat benar-benar bermain (pause/countdown aman)
            if (_gameManager == null || _gameManager.CurrentState == GameManager.GameState.Playing)
            {
                SpawnOne();
            }
            float wait = Mathf.Max(0.3f, interval + Random.Range(-intervalRandom, intervalRandom));
            yield return new WaitForSeconds(wait);
        }
    }

    private void SpawnOne()
    {
        if (fallingPrefabs == null || fallingPrefabs.Length == 0) return;
        var prefab = fallingPrefabs[Random.Range(0, fallingPrefabs.Length)];
        if (prefab == null) return;

        var bird = FindFirstObjectByType<BirdController>();
        float baseX = bird != null ? bird.transform.position.x : 0f;
        Vector3 pos = new Vector3(baseX + Random.Range(aheadMin, aheadMax), spawnY, 0f);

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

        var go = Instantiate(prefab, pos, Quaternion.identity);
        if (parent != null) go.transform.SetParent(parent, true);
        else Debug.LogWarning("[FallingSpawn] PARENT TIDAK KETEMU - spawn jatuh ke scene root!");
    }

    private void OnDrawGizmos()
    {
        var box = GetComponent<BoxCollider2D>();
        if (box == null) return;
        Gizmos.color = new Color(1f, 0.6f, 0.1f, 0.25f);   // oranye = zona dapur
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(box.offset, box.size);
        Gizmos.matrix = Matrix4x4.identity;
    }
}