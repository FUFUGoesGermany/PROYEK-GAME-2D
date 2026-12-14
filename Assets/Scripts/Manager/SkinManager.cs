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
        DontDestroyOnLoad(gameObject); // Agar data skin terbawa sampai ke Gameplay

        LoadData();
    }

    private void LoadData()
    {
        _ownedSkins.Clear();
        
        // 1. Cek skin default
        foreach (var skin in allSkins)
        {
            if (skin.isDefault) _ownedSkins.Add(skin.skinId);
        }

        // 2. Load skin yang pernah dibeli dari PlayerPrefs
        foreach (var skin in allSkins)
        {
            if (PlayerPrefs.GetInt($"Owned_{skin.skinId}", 0) == 1)
            {
                _ownedSkins.Add(skin.skinId);
            }
        }

        // 3. Load skin yang sedang dipakai
        _equippedSkinId = PlayerPrefs.GetString("EquippedSkin", "");
        if (string.IsNullOrEmpty(_equippedSkinId) || !_ownedSkins.Contains(_equippedSkinId))
        {
            // Fallback ke default kalau data korup/belum ada
            foreach (var skin in allSkins)
            {
                if (skin.isDefault) { _equippedSkinId = skin.skinId; break; }
            }
        }
    }

    public int GetCurrentFood() => PlayerPrefs.GetInt("food", 0);

    public bool IsOwned(string skinId) => _ownedSkins.Contains(skinId);
    public bool IsEquipped(string skinId) => _equippedSkinId == skinId;

    public bool TryBuySkin(string skinId)
    {
        SkinData skin = GetSkinData(skinId);
        if (skin == null || IsOwned(skinId)) return false;

        int food = GetCurrentFood();
        if (food < skin.price) return false;

        // Kurangi makanan & simpan
        PlayerPrefs.SetInt("food", food - skin.price);
        PlayerPrefs.SetInt($"Owned_{skin.skinId}", 1);
        _ownedSkins.Add(skin.skinId);
        return true;
    }

    public void EquipSkin(string skinId)
    {
        if (!IsOwned(skinId)) return;
        _equippedSkinId = skinId;
        PlayerPrefs.SetString("EquippedSkin", skinId);
    }

    public SkinData GetSkinData(string skinId)
    {
        foreach (var s in allSkins) if (s.skinId == skinId) return s;
        return null;
    }

    public SkinData GetEquippedSkin() => GetSkinData(_equippedSkinId);
}