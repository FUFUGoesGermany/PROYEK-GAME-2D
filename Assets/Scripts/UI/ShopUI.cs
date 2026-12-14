using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform skinListContainer; // Parent (Vertical Layout Group) untuk tombol-tombol skin
    [SerializeField] private GameObject skinButtonPrefab; // Prefab tombol skin
    [SerializeField] private TextMeshProUGUI totalFoodText; // Tampilan total makanan di pojok

    private void OnEnable()
    {
        RefreshUI();
    }

    public void RefreshUI()
    {
        if (SkinManager.Instance == null) return;

        if (totalFoodText != null) 
            totalFoodText.text = $"Makanan: {SkinManager.Instance.GetCurrentFood()}";

        // Hapus tombol lama
        foreach (Transform child in skinListContainer) Destroy(child.gameObject);

        // Buat tombol untuk setiap skin
        foreach (var skin in SkinManager.Instance.allSkins)
        {
            var btnObj = Instantiate(skinButtonPrefab, skinListContainer);
            var btn = btnObj.GetComponent<Button>();
            
            // Cari komponen teks di dalam prefab tombol (sesuaikan nama child-nya)
            var txtName = btnObj.transform.Find("TextName")?.GetComponent<TextMeshProUGUI>();
            var txtPrice = btnObj.transform.Find("TextPrice")?.GetComponent<TextMeshProUGUI>();
            var imgPreview = btnObj.GetComponentInChildren<Image>();

            if (txtName != null) txtName.text = skin.skinName;

            bool owned = SkinManager.Instance.IsOwned(skin.skinId);
            bool equipped = SkinManager.Instance.IsEquipped(skin.skinId);

            if (equipped)
            {
                if (txtPrice != null) txtPrice.text = "TERPAKAI";
                btn.interactable = false;
            }
            else if (owned)
            {
                if (txtPrice != null) txtPrice.text = "EQUIP";
                btn.onClick.AddListener(() => { SkinManager.Instance.EquipSkin(skin.skinId); RefreshUI(); });
            }
            else
            {
                if (txtPrice != null) txtPrice.text = $"{skin.price} 🍞";
                bool canBuy = SkinManager.Instance.GetCurrentFood() >= skin.price;
                btn.interactable = canBuy;
                btn.onClick.AddListener(() => { 
                    if(SkinManager.Instance.TryBuySkin(skin.skinId)) {
                        SkinManager.Instance.EquipSkin(skin.skinId);
                        RefreshUI(); 
                    }
                });
            }

            // Preview warna (jika pakai tint)
            if (imgPreview != null) imgPreview.color = skin.tintColor;
        }
    }
}