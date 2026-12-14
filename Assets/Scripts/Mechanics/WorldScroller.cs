using System.Collections;
using UnityEngine;

public class WorldScroller : MonoBehaviour
{
    [SerializeField] private float scrollSpeed = 5f;
    public bool isScrolling = true;
    [SerializeField] private GameManager gameManager;

    [Header("Hit Slow-Mo")]
    [SerializeField] private float hitSlowMultiplier = 0.35f;
    [SerializeField] private float hitSlowHold = 0.5f;
    [SerializeField] private float hitSlowRecover = 0.8f;

    [Header("Boost")]
    [SerializeField] private float boostRecover = 0.6f;

    private float _hitFactor = 1f;
    private float _boostFactor = 1f;
    private Coroutine _slowRoutine;
    private Coroutine _boostRoutine;

    void Update()
    {
        ScrollWorld();
    }

    public void ScrollWorld()
    {
        if (gameManager == null || gameManager.CurrentState != GameManager.GameState.Playing) return;
        transform.Translate(Vector3.left * (scrollSpeed * _hitFactor * _boostFactor) * Time.deltaTime);
    }

    public void TriggerHitSlowMo()
    {
        if (_slowRoutine != null) StopCoroutine(_slowRoutine);
        _slowRoutine = StartCoroutine(HitSlowMoRoutine());
    }

    public void TriggerBoost(float multiplier, float duration)
    {
        if (_boostRoutine != null) StopCoroutine(_boostRoutine);
        _boostRoutine = StartCoroutine(BoostRoutine(multiplier, duration));
    }

    private IEnumerator HitSlowMoRoutine()
    {
        _hitFactor = hitSlowMultiplier;
        yield return new WaitForSeconds(hitSlowHold);
        float t = 0f;
        while (t < hitSlowRecover)
        {
            t += Time.deltaTime;
            _hitFactor = Mathf.Lerp(hitSlowMultiplier, 1f, t / hitSlowRecover);
            yield return null;
        }
        _hitFactor = 1f;
        _slowRoutine = null;
    }

    private IEnumerator BoostRoutine(float multiplier, float duration)
    {
        _boostFactor = multiplier;
        yield return new WaitForSeconds(duration);
        float t = 0f;
        while (t < boostRecover)
        {
            t += Time.deltaTime;
            _boostFactor = Mathf.Lerp(multiplier, 1f, t / boostRecover);
            yield return null;
        }
        _boostFactor = 1f;
        _boostRoutine = null;
    }
}