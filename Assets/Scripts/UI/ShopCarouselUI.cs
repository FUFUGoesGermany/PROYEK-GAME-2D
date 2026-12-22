using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopCarouselUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image previewImage;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private TextMeshProUGUI coinText;
    [SerializeField] private Button leftButton;
    [SerializeField] private Button rightButton;
    [SerializeField] private Button actionButton;
    [SerializeField] private TextMeshProUGUI actionLabel;
    [SerializeField] private Image coinIcon;            // ikon koin di dalam tombol
    [SerializeField] private TextMeshProUGUI priceValue; // angka harga di dalam tombol
    [SerializeField] private GameObject lockBadge;      // overlay "?" / gembok di preview

    [Header("Preview Fallback")]
    [SerializeField] private Sprite fallbackPreviewSprite;

    [Header("Mystery & Reveal")]
    [Tooltip("Nama jadi ??? saat belum dimiliki (rekomendasi: OFF)")]
    [SerializeField] private bool hideNameWhenLocked = false;
    [Range(0.05f, 0.4f)] [SerializeField] private float silhouetteDarkness = 0.12f;
    [SerializeField] private float revealDuration = 0.6f;
    [SerializeField] private float revealPopScale = 1.15f;
    [SerializeField] private AudioClip revealSfx;

    [SerializeField] private Color affordColor = Color.white;
    [SerializeField] private Color cantAffordColor = new Color(0.62f, 0.62f, 0.65f, 1f);

    private int _index;
    private bool _revealing;
    private Coroutine _revealRoutine;

    private void OnEnable()
    {
        _index = IndexOfEquipped();
        Refresh();
        leftButton.onClick.AddListener(Prev);
        rightButton.onClick.AddListener(Next);
        actionButton.onClick.AddListener(OnAction);
    }

    private void OnDisable()
    {
        leftButton.onClick.RemoveListener(Prev);
        rightButton.onClick.RemoveListener(Next);
        actionButton.onClick.RemoveListener(OnAction);
        if (_revealRoutine != null) StopCoroutine(_revealRoutine);
        _revealing = false;
    }

    private void Update()
    {
        if (_revealing) return;
        if (Input.GetKeyDown(KeyCode.LeftArrow)) Prev();
        if (Input.GetKeyDown(KeyCode.RightArrow)) Next();
    }

    private int IndexOfEquipped()
    {
        if (SkinManager.Instance == null) return 0;
        var skins = SkinManager.Instance.allSkins;
        for (int i = 0; i < skins.Length; i++)
            if (SkinManager.Instance.IsEquipped(skins[i].skinId)) return i;
        return 0;
    }

    public void Prev() { if (_revealing) return; _index--; Wrap(); Refresh(); }
    public void Next() { if (_revealing) return; _index++; Wrap(); Refresh(); }

    private void Wrap()
    {
        int n = SkinManager.Instance != null ? SkinManager.Instance.allSkins.Length : 0;
        if (n <= 0) { _index = 0; return; }
        if (_index < 0) _index = n - 1;
        if (_index >= n) _index = 0;
    }

    private void Refresh()
    {
        if (SkinManager.Instance == null) return;
        var skins = SkinManager.Instance.allSkins;
        if (skins == null || skins.Length == 0) return;

        var skin = skins[_index];
        bool owned = SkinManager.Instance.IsOwned(skin.skinId);
        bool equipped = SkinManager.Instance.IsEquipped(skin.skinId);
        int food = SkinManager.Instance.GetCurrentFood();
        bool canBuy = food >= skin.price;

        // Preview: owned = warna penuh; locked = silhouette gelap berbisik warna
        if (previewImage != null)
        {
            previewImage.sprite = (skin.idleFrames != null && skin.idleFrames.Length > 0)
                ? skin.idleFrames[0] : fallbackPreviewSprite;
            previewImage.color = owned ? skin.tintColor : skin.tintColor * silhouetteDarkness;
            previewImage.rectTransform.localScale = Vector3.one;
        }
        if (lockBadge != null) lockBadge.SetActive(!owned);

        if (nameText != null)
            nameText.text = (!owned && hideNameWhenLocked) ? "???" : skin.skinName;
        if (coinText != null) coinText.text = $"{food}";

        if (actionLabel != null && actionButton != null)
        {
            if (equipped)
            {
                actionLabel.text = "TERPAKAI";
                SetPriceVisible(false);
                    
                actionButton.interactable = false;
            }
            else if (owned)
            {
                actionLabel.text = "PAKAI";
                SetPriceVisible(false);
                actionButton.interactable = true;
                actionLabel.color = affordColor;
            }
            else
            {
                actionLabel.text = "UNLOCK";
                SetPriceVisible(true);
                if (priceValue != null) priceValue.text = $"{skin.price}";
                actionButton.interactable = canBuy && !_revealing;

                Color c = canBuy ? affordColor : cantAffordColor;   // abu-abu = belum mampu
                actionLabel.color = c;
                if (priceValue != null) priceValue.color = c;
                if (coinIcon != null) coinIcon.color = c;
            }
        }

        if (statusText != null)
        {
            if (equipped) statusText.text = "Sedang dipakai";
            else if (owned) statusText.text = "Dimiliki";
            else statusText.text = canBuy ? "Tersedia untuk dibuka" : $"Kurang {skin.price - food} makanan";
        }

        leftButton.interactable = !_revealing;
        rightButton.interactable = !_revealing;
    }

    private void SetPriceVisible(bool visible)
    {
        if (coinIcon != null) coinIcon.gameObject.SetActive(visible);
        if (priceValue != null) priceValue.gameObject.SetActive(visible);
    }

    private void OnAction()
    {
        if (_revealing || SkinManager.Instance == null) return;
        var skin = SkinManager.Instance.allSkins[_index];

        if (SkinManager.Instance.IsOwned(skin.skinId))
        {
            SkinManager.Instance.EquipSkin(skin.skinId);
            Refresh();
            return;
        }

        if (SkinManager.Instance.TryBuySkin(skin.skinId))
        {
            _revealing = true;
            leftButton.interactable = false;
            rightButton.interactable = false;
            actionButton.interactable = false;
            _revealRoutine = StartCoroutine(RevealRoutine(skin));
        }
    }

    private IEnumerator RevealRoutine(SkinData skin)
    {
        if (revealSfx != null) AudioManager.Ensure().PlaySFX(revealSfx);

        Color from = skin.tintColor * silhouetteDarkness;
        float t = 0f;
        while (t < revealDuration)
        {
            t += Time.unscaledDeltaTime;
            float k = EaseOutCubic(Mathf.Clamp01(t / revealDuration));
            if (previewImage != null)
            {
                previewImage.color = Color.Lerp(from, skin.tintColor, k);
                float pop = 1f + (revealPopScale - 1f) * Mathf.Sin(k * Mathf.PI);
                previewImage.rectTransform.localScale = Vector3.one * pop;
            }
            yield return null;
        }

        if (previewImage != null)
        {
            previewImage.color = skin.tintColor;
            previewImage.rectTransform.localScale = Vector3.one;
        }
        if (lockBadge != null) lockBadge.SetActive(false);

        SkinManager.Instance.EquipSkin(skin.skinId);   // reveal selesai = langsung dipakai
        _revealing = false;
        _revealRoutine = null;
        Refresh();
    }

    private static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);
}