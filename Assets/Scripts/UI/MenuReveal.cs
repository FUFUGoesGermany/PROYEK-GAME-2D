using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class MenuReveal : MonoBehaviour
{
    [SerializeField] private TitleFlowController titleFlow;
    [SerializeField] private float fadeDuration = 0.6f;
    [SerializeField] private float stagger = 0.12f;
    [SerializeField] private float riseOffset = 24f;   // px: elemen naik tipis sambil fade
    [Tooltip("Urutan muncul: judul dulu, lalu tombol satu per satu. Kosong = fade seluruh panel sekaligus.")]
    [SerializeField] private RectTransform[] revealOrder;

    private CanvasGroup _cg;
    private CanvasGroup[] _itemCg;
    private Vector2[] _itemBasePos;
    private bool _revealed;

    private void Awake()
    {
        _cg = GetComponent<CanvasGroup>();
        if (titleFlow == null) titleFlow = FindFirstObjectByType<TitleFlowController>();

        _itemCg = new CanvasGroup[revealOrder.Length];
        _itemBasePos = new Vector2[revealOrder.Length];
        for (int i = 0; i < revealOrder.Length; i++)
        {
            if (revealOrder[i] == null) continue;
            _itemBasePos[i] = revealOrder[i].anchoredPosition;
            var cg = revealOrder[i].GetComponent<CanvasGroup>();
            if (cg == null) cg = revealOrder[i].gameObject.AddComponent<CanvasGroup>();
            _itemCg[i] = cg;
        }
        HideInstant();
    }

    private void OnEnable()
    {
        if (titleFlow != null) titleFlow.OnMenuArrived += HandleArrived;
        if (_revealed) ShowInstant();                       // balik dari Shop/Settings = langsung tampil
        else if (titleFlow != null && titleFlow.State == TitleFlowController.FlowState.Menu) Reveal();
    }

    private void OnDisable()
    {
        if (titleFlow != null) titleFlow.OnMenuArrived -= HandleArrived;
        StopAllCoroutines();
    }

    private void HandleArrived() => Reveal();

    public void Reveal()
    {
        if (_revealed) { ShowInstant(); return; }
        _revealed = true;
        StopAllCoroutines();
        StartCoroutine(RevealRoutine());
    }

    private IEnumerator RevealRoutine()
    {
        _cg.alpha = 1f;
        _cg.blocksRaycasts = false;   // tidak bisa diklik selama fade
        _cg.interactable = false;

        if (_itemCg.Length == 0)
        {
            float t = 0f;
            while (t < fadeDuration)
            {
                t += Time.unscaledDeltaTime;
                _cg.alpha = Ease(Mathf.Clamp01(t / fadeDuration));
                yield return null;
            }
            _cg.alpha = 1f;
        }
        else
        {
            for (int i = 0; i < _itemCg.Length; i++)
            {
                if (_itemCg[i] == null) continue;
                StartCoroutine(FadeItem(i));
                yield return new WaitForSecondsRealtime(stagger);
            }
            yield return new WaitForSecondsRealtime(fadeDuration);
        }

        _cg.interactable = true;
        _cg.blocksRaycasts = true;
    }

    private IEnumerator FadeItem(int i)
    {
        var cg = _itemCg[i];
        var rt = revealOrder[i];
        Vector2 from = _itemBasePos[i] + Vector2.down * riseOffset;

        cg.alpha = 0f;
        rt.anchoredPosition = from;

        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            float k = Ease(Mathf.Clamp01(t / fadeDuration));
            cg.alpha = k;
            rt.anchoredPosition = Vector2.Lerp(from, _itemBasePos[i], k);
            yield return null;
        }
        cg.alpha = 1f;
        rt.anchoredPosition = _itemBasePos[i];
    }

    private void HideInstant()
    {
        _cg.alpha = 0f;
        _cg.interactable = false;
        _cg.blocksRaycasts = false;
        for (int i = 0; i < _itemCg.Length; i++)
            if (_itemCg[i] != null) _itemCg[i].alpha = 0f;
    }

    private void ShowInstant()
    {
        _cg.alpha = 1f;
        _cg.interactable = true;
        _cg.blocksRaycasts = true;
        for (int i = 0; i < _itemCg.Length; i++)
        {
            if (_itemCg[i] == null) continue;
            _itemCg[i].alpha = 1f;
            revealOrder[i].anchoredPosition = _itemBasePos[i];
        }
    }

    private static float Ease(float t) => 1f - Mathf.Pow(1f - t, 3f);
}