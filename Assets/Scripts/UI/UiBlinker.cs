using UnityEngine;

public class UiBlinker : MonoBehaviour
{
    [SerializeField] private float frequency = 0.8f;
    [SerializeField, Range(0f, 1f)] private float minAlpha = 0.15f;
    private CanvasGroup _group;

    private void Awake()
    {
        _group = GetComponent<CanvasGroup>();
        if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
    }

    private void Update()
    {
        float wave = (Mathf.Sin(Time.time * frequency * Mathf.PI * 2f) + 1f) * 0.5f;
        _group.alpha = Mathf.Lerp(minAlpha, 1f, wave);
    }
}