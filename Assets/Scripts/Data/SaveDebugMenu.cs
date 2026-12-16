#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public static class SaveDebugMenu
{
    [MenuItem("FlapFufu/Save/Print Save Data")]
    private static void PrintSave()
    {
        Debug.Log("[SaveSystem] ISI SAVE:\n" + JsonUtility.ToJson(SaveSystem.Data, true));
    }

    [MenuItem("FlapFufu/Save/Reset Save Data")]
    private static void ResetSave() => SaveSystem.ResetAll();

    [MenuItem("FlapFufu/Save/Debug: +50 Food")]
    private static void GrantFood()
    {
        SaveSystem.Data.food += 50;
        SaveSystem.Save();
        Debug.Log($"[SaveSystem] Food sekarang: {SaveSystem.Data.food}");
    }

    [MenuItem("FlapFufu/Save/Debug: Buy+Equip skin non-default (Play Mode di MainMenu!)")]
    private static void DebugBuyEquipSkin()
    {
        if (SkinManager.Instance == null)
        {
            Debug.LogWarning("Jalankan saat Play Mode di scene MainMenu!");
            return;
        }
        SaveSystem.Data.food += 999;
        SaveSystem.Save();
        foreach (var s in SkinManager.Instance.allSkins)
        {
            if (s.isDefault) continue;
            SkinManager.Instance.TryBuySkin(s.skinId);
            SkinManager.Instance.EquipSkin(s.skinId);
            Debug.Log($"[SaveSystem] Skin dibeli+equip: {s.skinName} | food sisa: {SaveSystem.Data.food}");
            break;
        }
    }
}
#endif