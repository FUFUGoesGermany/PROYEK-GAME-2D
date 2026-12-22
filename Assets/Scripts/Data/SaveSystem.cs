using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SaveData
{
    public int version = 1;
    public bool audioMuted = false;
    

    [Header("Currency")]
    public int food = 0;

    [Header("Skins")]
    public List<string> ownedSkins = new List<string>();
    public string equippedSkin = "";

    [Header("Progress")]
    public List<int> bestStars = new List<int>();   // per index level

    [Header("Settings")]
    public float volMaster = 1f;
    public float volBgm = 0.7f;
    public float volSfx = 0.9f;
    public string webcamDevice = "";

    [Header("Stats")]
    public int totalRuns = 0;
    public int totalWins = 0;
    public List<float> bestTimes = new List<float>();   // per index level (detik)
}

public static class SaveSystem
{
    private const string Key = "ff_save_v1";
    private static SaveData _data;
    public static bool IsFreshSave { get; private set; }

    public static SaveData Data
    {
        get
        {
            if (_data == null) Load();
            return _data;
        }
    }

    public static void Load()
    {
        _data = null;
        string json = PlayerPrefs.GetString(Key, "");
        if (!string.IsNullOrEmpty(json))
        {
            try { _data = JsonUtility.FromJson<SaveData>(json); }
            catch (Exception e) { Debug.LogWarning($"[SaveSystem] Save rusak, mulai baru: {e.Message}"); }
        }
        IsFreshSave = (_data == null);
        if (_data == null) _data = new SaveData();
        if (_data.ownedSkins == null) _data.ownedSkins = new List<string>();
        if (_data.bestStars == null) _data.bestStars = new List<int>();
        if (_data.bestTimes == null) _data.bestTimes = new List<float>();

        MigrateOldKeys();
    }

    // Impor progress dari kunci PlayerPrefs lama, lalu hapus kunci lamanya
    private static void MigrateOldKeys()
    {
        if (PlayerPrefs.HasKey("food")) _data.food = PlayerPrefs.GetInt("food", _data.food);
        if (PlayerPrefs.HasKey("EquippedSkin"))
        {
            string s = PlayerPrefs.GetString("EquippedSkin", "");
            if (!string.IsNullOrEmpty(s)) _data.equippedSkin = s;
        }
        if (PlayerPrefs.HasKey("vol_master")) _data.volMaster = PlayerPrefs.GetFloat("vol_master", _data.volMaster);
        if (PlayerPrefs.HasKey("vol_bgm")) _data.volBgm = PlayerPrefs.GetFloat("vol_bgm", _data.volBgm);
        if (PlayerPrefs.HasKey("vol_sfx")) _data.volSfx = PlayerPrefs.GetFloat("vol_sfx", _data.volSfx);
        if (PlayerPrefs.HasKey("FlapFufu_WebcamDeviceName")) _data.webcamDevice = PlayerPrefs.GetString("FlapFufu_WebcamDeviceName", _data.webcamDevice);

        PlayerPrefs.DeleteKey("food");
        PlayerPrefs.DeleteKey("EquippedSkin");
        PlayerPrefs.DeleteKey("vol_master");
        PlayerPrefs.DeleteKey("vol_bgm");
        PlayerPrefs.DeleteKey("vol_sfx");
        PlayerPrefs.DeleteKey("FlapFufu_WebcamDeviceName");
    }

    public static void Save()
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
        PlayerPrefs.Save();
    }

    public static void ResetAll()
    {
        _data = new SaveData();
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
        Debug.Log("[SaveSystem] Save data direset ke default.");
    }

    // ===== Rekor bintang =====
    public static int GetBestStars(int levelIndex)
    {
        var list = Data.bestStars;
        while (list.Count <= levelIndex) list.Add(0);
        return list[levelIndex];
    }

    public static void SubmitStars(int levelIndex, int stars)
    {
        var list = Data.bestStars;
        while (list.Count <= levelIndex) list.Add(0);
        if (stars > list[levelIndex])
        {
            list[levelIndex] = stars;
            Save();
            Debug.Log($"[SaveSystem] Rekor bintang level {levelIndex + 1} = {stars}");
        }
    }

    public static float GetBestTime(int levelIndex)
    {
        var list = Data.bestTimes;
        while (list.Count <= levelIndex) list.Add(float.MaxValue);
        return list[levelIndex];
    }

    // true = rekor baru
    public static bool SubmitTime(int levelIndex, float time)
    {
        var list = Data.bestTimes;
        while (list.Count <= levelIndex) list.Add(float.MaxValue);
        if (time < list[levelIndex])
        {
            list[levelIndex] = time;
            Save();
            return true;
        }
        return false;
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("FlapFufu/Reset Save Data")]
    private static void EditorReset() => ResetAll();
#endif
}