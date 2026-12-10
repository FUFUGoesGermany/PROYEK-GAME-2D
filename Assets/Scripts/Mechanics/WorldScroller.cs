using System.Collections;
using UnityEngine;

public class WorldScroller : MonoBehaviour
{
    [SerializeField] private float scrollSpeed = 5f;
    public bool isScrolling = true;
    [SerializeField] private GameManager gameManager;

    [Header("Hit Slow-Mo")]
    [Tooltip("Pengali kecepatan saat bird kena damage (0.35 = melambat 65%)")]
    [SerializeField] private float hitSlowMultiplier = 0.35f;
    [SerializeField] private float hitSlowHold = 0.5f;
    [SerializeField] private float hitSlowRecover = 0.8f;

    private float _speedMultiplier = 1f;
    private Coroutine _slowRoutine;

    void Update()
    {
        ScrollWorld();
    }

    public void ScrollWorld()
    {
        if (gameManager == null || gameManager.CurrentState != GameManager.GameState.Playing)
        {
            return;
        }
        transform.Translate(Vector3.left * scrollSpeed * _speedMultiplier * Time.deltaTime);
    }

    // Dipanggil BirdController saat bird kena damage
    public void TriggerHitSlowMo()
    {
        if (_slowRoutine != null) StopCoroutine(_slowRoutine);
        _slowRoutine = StartCoroutine(HitSlowMoRoutine());
    }

    private IEnumerator HitSlowMoRoutine()
    {
        _speedMultiplier = hitSlowMultiplier;
        yield return new WaitForSeconds(hitSlowHold);

        float t = 0f;
        while (t < hitSlowRecover)
        {
            t += Time.deltaTime;
            _speedMultiplier = Mathf.Lerp(hitSlowMultiplier, 1f, t / hitSlowRecover);
            yield return null;
        }

        _speedMultiplier = 1f;
        _slowRoutine = null;
    }
}