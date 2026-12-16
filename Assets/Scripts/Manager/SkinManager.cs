using System.Collections.Generic;
using UnityEngine;

public class SkinManager : MonoBehaviour
{
    public static SkinManager Instance { get; private set; }

    [Header("Daftar Semua Skin")]
    public SkinData[] allSkins;

    private string _equippedSkinId;
    private HashSet<string> _ownedSkins = new HashSet<string>();

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadData();
    }

    private void LoadData()
    {
        _ownedSkins.Clear();
        var save = SaveSystem.Data;

        // Migrasi satu kali dari kunci lama Owned_<id>
        foreach (var skin in allSkins)
        {
            if (save.ownedSkins.Contains(skin.skinId)) continue;
            if (PlayerPrefs.GetInt($"Owned_{skin.skinId}", 0) == 1)
            {
                save.ownedSkins.Add(skin.skinId);
                PlayerPrefs.DeleteKey($"Owned_{skin.skinId}");
            }
        }

        foreach (var skin in allSkins)
            if (skin.isDefault) _ownedSkins.Add(skin.skinId);

        foreach (var id in save.ownedSkins) _ownedSkins.Add(id);

        _equippedSkinId = save.equippedSkin;
        if (string.IsNullOrEmpty(_equippedSkinId) || !_ownedSkins.Contains(_equippedSkinId))
        {
            foreach (var skin in allSkins)
                if (skin.isDefault) { _equippedSkinId = skin.skinId; break; }
        }
    }

    public int GetCurrentFood() => SaveSystem.Data.food;
    public bool IsOwned(string skinId) => _ownedSkins.Contains(skinId);
    public bool IsEquipped(string skinId) => _equippedSkinId == skinId;

    public bool TryBuySkin(string skinId)
    {
        SkinData skin = GetSkinData(skinId);
        if (skin == null || IsOwned(skinId)) return false;

        var save = SaveSystem.Data;
        if (save.food < skin.price) return false;

        save.food -= skin.price;
        save.ownedSkins.Add(skin.skinId);
        _ownedSkins.Add(skin.skinId);
        SaveSystem.Save();
        return true;
    }

    public void EquipSkin(string skinId)
    {
        if (!IsOwned(skinId)) return;
        _equippedSkinId = skinId;
        SaveSystem.Data.equippedSkin = skinId;
        SaveSystem.Save();
    }

    public SkinData GetSkinData(string skinId)
    {
        foreach (var s in allSkins) if (s.skinId == skinId) return s;
        return null;
    }

    public SkinData GetEquippedSkin() => GetSkinData(_equippedSkinId);
}