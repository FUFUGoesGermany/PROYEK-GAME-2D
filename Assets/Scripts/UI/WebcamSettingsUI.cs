using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WebcamSettingsUI : MonoBehaviour
{
    [Header("Isi Panel Settings")]
    [SerializeField] private TMP_Dropdown deviceDropdown;
    [SerializeField] private Button applyButton;
    [SerializeField] private TextMeshProUGUI confirmText;

    private readonly List<string> _names = new List<string>();

    private void OnEnable()
    {
        RefreshDeviceList(); // panel dibuka -> list device selalu segar
        if (applyButton != null) applyButton.onClick.AddListener(Apply);
    }

    private void OnDisable()
    {
        if (applyButton != null) applyButton.onClick.RemoveAllListeners();
    }

    private void RefreshDeviceList()
    {
        _names.Clear();
        _names.Add("Default (perangkat otomatis)");
        foreach (var d in WebCamTexture.devices)
            _names.Add(d.name);

        deviceDropdown.ClearOptions();
        deviceDropdown.AddOptions(_names);

        int idx = 0;
        string saved = WebcamSettings.DeviceName;
        if (!string.IsNullOrEmpty(saved))
        {
            int found = _names.IndexOf(saved);
            if (found > 0) idx = found;
        }
        deviceDropdown.value = idx;
        deviceDropdown.RefreshShownValue();
    }

    private void Apply()
    {
        int i = deviceDropdown.value;
        WebcamSettings.DeviceName = (i <= 0) ? "" : _names[i];

        if (confirmText != null)
            confirmText.text = (i <= 0)
                ? "Tersimpan: Default — dipakai saat masuk game."
                : $"Tersimpan: {_names[i]} — dipakai saat masuk game.";
    }
}