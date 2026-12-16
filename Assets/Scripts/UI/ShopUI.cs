using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform skinListContainer;   // Content (Vertical Layout Group)
    [SerializeField] private GameObject skinButtonPrefab;
    [SerializeField] private TextMeshProUGUI totalFoodText; // teks koin di header shop

    [Header("Warna Kartu")]
    [SerializeField] private Color equippedColor = new Color(0.25f, 0.7f, 0.35f, 1f);
    [SerializeField] private Color ownedColor = new Color(0.25f, 0.45f, 0.85f, 1f);
    [SerializeField] private Color lockedColor = new Color(0.22f, 0.22f, 0.26f, 1f);
    [SerializeField] private Color cantBuyPriceColor = new Color(0.9f, 0.3f, 0.3f, 1f);
    [SerializeField] private Color normalPriceColor = Color.white;

    private void OnEnable() => RefreshUI();

    public void RefreshUI()
    {
        if (SkinManager.Instance == null) return;

        if (totalFoodText != null)
            totalFoodText.text = $"{SkinManager.Instance.GetCurrentFood()}";

        // bersihkan kartu lama
        foreach (Transform child in skinListContainer) Destroy(child.gameObject);

        foreach (var skin in SkinManager.Instance.allSkins)
        {
            var btnObj = Instantiate(skinButtonPrefab, skinListContainer);
            btnObj.name = $"Card_{skin.skinId}";
            var btn = btnObj.GetComponent<Button>();

            var txtName = btnObj.transform.Find("TextName")?.GetComponent<TextMeshProUGUI>();
            var txtPrice = btnObj.transform.Find("TextPrice")?.GetComponent<TextMeshProUGUI>();
            var imgPreview = btnObj.transform.Find("Preview")?.GetComponent<Image>();
            var imgBg = btnObj.GetComponent<Image>();

            if (txtName != null) txtName.text = skin.skinName;
            if (imgPreview != null) imgPreview.color = skin.tintColor;

            bool owned = SkinManager.Instance.IsOwned(skin.skinId);
            bool equipped = SkinManager.Instance.IsEquipped(skin.skinId);
            bool canBuy = SkinManager.Instance.GetCurrentFood() >= skin.price;

            if (imgBg != null)
                imgBg.color = equipped ? equippedColor : (owned ? ownedColor : lockedColor);

            string id = skin.skinId;   // tangkap id untuk closure lambda

            if (equipped)
            {
                if (txtPrice != null) { txtPrice.text = "TERPAKAI"; txtPrice.color = Color.white; }
                btn.interactable = false;
            }
            else if (owned)
            {
                if (txtPrice != null) { txtPrice.text = "EQUIP"; txtPrice.color = Color.white; }
                btn.interactable = true;
                btn.onClick.AddListener(() => { SkinManager.Instance.EquipSkin(id); RefreshUI(); });
            }
            else
            {
                if (txtPrice != null)
                {
                    txtPrice.text = $"{skin.price}";
                    txtPrice.color = canBuy ? normalPriceColor : cantBuyPriceColor;
                }
                btn.interactable = canBuy;
                btn.onClick.AddListener(() =>
                {
                    if (SkinManager.Instance.TryBuySkin(id))
                    {
                        SkinManager.Instance.EquipSkin(id);
                        RefreshUI();
                    }
                });
            }
        }
    }
}