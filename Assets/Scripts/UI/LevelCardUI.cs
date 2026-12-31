using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Button))]
public class LevelCardUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Frame (2 versi: idle & hover)")]
    [SerializeField] private Image frameImage;
    [SerializeField] private Sprite idleFrame;    // frame putih
    [SerializeField] private Sprite hoverFrame;   // frame kuning

    [Header("Badge (opsional, ikut swap)")]
    [SerializeField] private Image badgeImage;
    [SerializeField] private Sprite idleBadge;    // lingkaran putih polos
    [SerializeField] private Sprite hoverBadge;   // lingkaran kuning + centang

    [Header("Feedback Klik")]
    [SerializeField] private Image flashOverlay;  // Image putih seukuran kartu, alpha 0, raycast OFF
    [SerializeField] private float flashDuration = 0.28f;

    [Header("Transisi")]
    [SerializeField] private SceneFadeTransition transition;
    [SerializeField] private int levelIndex;      // 0 = Level 1, 1 = Level 2

    private Button _btn;
    private bool _busy;

    private void Awake()
    {
        _btn = GetComponent<Button>();
        if (transition == null) transition = FindFirstObjectByType<SceneFadeTransition>();
        _btn.onClick.AddListener(OnClick);
        ApplyIdle();
    }

    private void OnDestroy()
    {
        if (_btn != null) _btn.onClick.RemoveListener(OnClick);
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (_busy) return;
        if (frameImage != null && hoverFrame != null) frameImage.sprite = hoverFrame;
        if (badgeImage != null && hoverBadge != null) badgeImage.sprite = hoverBadge;
    }

    public void OnPointerExit(PointerEventData e)
    {
        if (_busy) return;
        ApplyIdle();
    }

    private void ApplyIdle()
    {
        if (frameImage != null && idleFrame != null) frameImage.sprite = idleFrame;
        if (badgeImage != null && idleBadge != null) badgeImage.sprite = idleBadge;
    }

    private void OnClick()
    {
        if (_busy || transition == null) return;
        _busy = true;
        StartCoroutine(ClickThenFade());
    }

    private IEnumerator ClickThenFade()
    {
        if (flashOverlay != null)
        {
            // dua denyut flash cepat = "klik terdaftar!"
            float t = 0f;
            while (t < flashDuration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / flashDuration);
                float a = Mathf.Abs(Mathf.Cos(k * Mathf.PI * 2f)) * 0.85f;
                flashOverlay.color = new Color(1f, 1f, 1f, a);
                yield return null;
            }
            flashOverlay.color = new Color(1f, 1f, 1f, 0f);
        }
        else
        {
            yield return new WaitForSecondsRealtime(0.12f);
        }

        transition.FadeToLevel(levelIndex);
    }
}