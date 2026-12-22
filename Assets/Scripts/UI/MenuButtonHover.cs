using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MenuButtonHover : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [Header("Gerak")]
    [SerializeField] private float hoverScale = 1.08f;
    [SerializeField] private float hoverLift = 10f;     // px naik saat hover
    [SerializeField] private float pressScale = 0.96f;  // sedikit menekan saat klik
    [SerializeField] private float smooth = 14f;        // kecepatan easing

    [Header("Warna")]
    [SerializeField] private Graphic targetGraphic;     // kosong = auto (targetGraphic Button / Graphic sendiri)
    [SerializeField] private Color hoverColor = new Color(1f, 0.84f, 0.25f, 1f);

    [Header("Suara (opsional)")]
    [SerializeField] private AudioClip hoverClip;       // tick lembut; kosong = senyap

    private RectTransform _rt;
    private Vector2 _basePos;
    private Vector3 _baseScale;
    private Color _normalColor = Color.white;
    private bool _hover, _press;
    private float _scale = 1f, _lift = 0f, _colorT = 0f;

    private void Awake()
    {
        _rt = GetComponent<RectTransform>();
        _basePos = _rt.anchoredPosition;
        _baseScale = _rt.localScale;

        if (targetGraphic == null)
        {
            var btn = GetComponent<Button>();
            targetGraphic = (btn != null && btn.targetGraphic != null) ? btn.targetGraphic : GetComponent<Graphic>();
        }
        if (targetGraphic != null) _normalColor = targetGraphic.color;
    }

    public void OnPointerEnter(PointerEventData e)
    {
        _hover = true;
        if (hoverClip != null) AudioManager.Ensure().PlaySFX(hoverClip, 0.6f);
    }
    public void OnPointerExit(PointerEventData e) { _hover = false; _press = false; }
    public void OnPointerDown(PointerEventData e) { _press = true; }
    public void OnPointerUp(PointerEventData e) { _press = false; }

    private void Update()
    {
        float targetScale = _press ? pressScale : (_hover ? hoverScale : 1f);
        float targetLift = _hover ? (_press ? hoverLift * 0.4f : hoverLift) : 0f;
        float targetColor = _hover ? 1f : 0f;

        float k = 1f - Mathf.Exp(-smooth * Time.unscaledDeltaTime);
        _scale = Mathf.Lerp(_scale, targetScale, k);
        _lift = Mathf.Lerp(_lift, targetLift, k);
        _colorT = Mathf.Lerp(_colorT, targetColor, k);

        _rt.localScale = _baseScale * _scale;
        _rt.anchoredPosition = _basePos + Vector2.up * _lift;
        if (targetGraphic != null)
            targetGraphic.color = Color.Lerp(_normalColor, hoverColor, _colorT);
    }

    private void OnDisable()
    {
        // panel disembunyikan -> kembalikan posisi/scale/warna agar tidak "nyangkut"
        _hover = false; _press = false;
        _scale = 1f; _lift = 0f; _colorT = 0f;
        if (_rt != null)
        {
            _rt.localScale = _baseScale;
            _rt.anchoredPosition = _basePos;
        }
        if (targetGraphic != null) targetGraphic.color = _normalColor;
    }
}