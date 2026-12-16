using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopCarouselUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image previewImage;          // preview besar di tengah kartu
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private TextMeshProUGUI coinText;
    [SerializeField] private Button leftButton;
    [SerializeField] private Button rightButton;
    [SerializeField] private Button actionButton;
    [SerializeField] private TextMeshProUGUI actionLabel;

    [Header("Preview Fallback")]
    [Tooltip("Sprite Fufu pose glide, dipakai kalau skin belum punya sprite sendiri")]
    [SerializeField] private Sprite fallbackPreviewSprite;

    private int _index;

    private void OnEnable()
    {
        _index = IndexOfEquipped();   // buka langsung di skin yang sedang dipakai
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
    }

    private void Update()
    {
        // Bonus: navigasi keyboard seperti referensi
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

    public void Prev() { _index--; Wrap(); Refresh(); }
    public void Next() { _index++; Wrap(); Refresh(); }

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

        // Preview: sprite idle skin kalau ada, kalau tidak fallback + tint
        if (previewImage != null)
        {
            previewImage.sprite = (skin.idleFrames != null && skin.idleFrames.Length > 0)
                ? skin.idleFrames[0]
                : fallbackPreviewSprite;
            previewImage.color = skin.tintColor;
        }

        if (nameText != null) nameText.text = skin.skinName;
        if (coinText != null) coinText.text = $"{food}";

        if (actionLabel != null && actionButton != null)
        {
            if (equipped)      { actionLabel.text = "EQUIPPED"; actionButton.interactable = false; }
            else if (owned)    { actionLabel.text = "EQUIP"; actionButton.interactable = true; }
            else               { actionLabel.text = $"BUY - {skin.price}"; actionButton.interactable = canBuy; }
        }

        if (statusText != null)
        {
            if (equipped)   statusText.text = "(Equipped)";
            else if (owned) statusText.text = "(Owned)";
            else            statusText.text = canBuy ? "(Available for purchase)" : $"(Insufficient food: {skin.price - food})";
        }
    }

    private void OnAction()
    {
        if (SkinManager.Instance == null) return;
        var skin = SkinManager.Instance.allSkins[_index];

        if (SkinManager.Instance.IsOwned(skin.skinId))
        {
            SkinManager.Instance.EquipSkin(skin.skinId);
        }
        else if (SkinManager.Instance.TryBuySkin(skin.skinId))
        {
            SkinManager.Instance.EquipSkin(skin.skinId);   // auto-equip setelah beli = kepuasan instan
        }

        Refresh();
    }
}