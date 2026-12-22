#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public static class AudioFactoryEditor
{
    [MenuItem("FlapFufu/Audio/Terapkan Volume Inspector ke Save")]
    private static void ApplyInspectorVolumes()
    {
        var am = Object.FindFirstObjectByType<AudioManager>();
        if (am == null)
        {
            Debug.LogWarning("[AudioFactory] AudioManager tidak ada di scene yang terbuka. Buka scene MainMenu dulu, lalu ulangi.");
            return;
        }

        var so = new SerializedObject(am);
        float m = so.FindProperty("masterVolume").floatValue;
        float b = so.FindProperty("bgmVolume").floatValue;
        float s = so.FindProperty("sfxVolume").floatValue;

        SaveSystem.Data.volMaster = m;
        SaveSystem.Data.volBgm = b;
        SaveSystem.Data.volSfx = s;
        SaveSystem.Save();

        Debug.Log($"[AudioFactory] Volume pabrik diterapkan ke save: Master={m:0.00} BGM={b:0.00} SFX={s:0.00}. Nilai ini tetap sampai diterapkan ulang.");
    }

    [MenuItem("FlapFufu/Audio/Lihat Volume Save Aktif")]
    private static void PrintActiveVolumes()
    {
        var d = SaveSystem.Data;
        Debug.Log($"[AudioFactory] Save aktif: Master={d.volMaster:0.00} BGM={d.volBgm:0.00} SFX={d.volSfx:0.00} | Muted={d.audioMuted}");
    }
}
#endif