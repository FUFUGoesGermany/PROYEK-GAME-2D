using UnityEngine;
using System.Reflection;

[DefaultExecutionOrder(-100)] // Awake lebih dulu dari script sample
public class WebcamDeviceApplier : MonoBehaviour
{
    [SerializeField] private string[] candidateFieldNames = new string[]
    {
        "_deviceName", "deviceName", "_webCamDeviceName", "webCamDeviceName"
    };

    private void Awake()
    {
        string saved = WebcamSettings.DeviceName;
        if (string.IsNullOrEmpty(saved)) return;

        // verifikasi device masih ada (mis. OBS mati -> fallback default)
        bool exists = false;
        foreach (var d in WebCamTexture.devices)
            if (d.name == saved) { exists = true; break; }

        if (!exists)
        {
            Debug.LogWarning($"[WebcamApplier] Device '{saved}' tidak ditemukan. Pakai default.");
            return;
        }

        int applied = 0;
        foreach (var mb in Resources.FindObjectsOfTypeAll<MonoBehaviour>())
        {
            if (mb == null || !mb.gameObject.scene.isLoaded) continue;
            var type = mb.GetType();
            if (type.Name != "WebcamSource") continue;

            foreach (var fieldName in candidateFieldNames)
            {
                var f = type.GetField(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (f != null && f.FieldType == typeof(string))
                {
                    f.SetValue(mb, saved);
                    applied++;
                    Debug.Log($"[WebcamApplier] Device '{saved}' diterapkan ke WebcamSource.{fieldName}");
                    break;
                }
            }
        }

        if (applied == 0)
            Debug.LogWarning("[WebcamApplier] WebcamSource tidak ditemukan / field device tidak dikenali.");
    }
}