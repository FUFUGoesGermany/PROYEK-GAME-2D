using UnityEngine;
using UnityEngine.UI;

public class SettingsUI : MonoBehaviour
{
    [Header("Volume Toggle (desain Dina: kotak On / Off)")]
    [SerializeField] private Button btnOn;
    [SerializeField] private Button btnOff;
    [SerializeField] private Image imgOn;
    [SerializeField] private Image imgOff;

    [Header("Warna")]
    [SerializeField] private Color selectedColor = new Color(0.10f, 0.85f, 0.20f, 1f);  // hijau
    [SerializeField] private Color unselectedColor = new Color(0.82f, 0.82f, 0.82f, 1f); // abu

    private void OnEnable()
    {
        if (btnOn != null) btnOn.onClick.AddListener(SetOn);
        if (btnOff != null) btnOff.onClick.AddListener(SetOff);
        Refresh();
    }

    private void OnDisable()
    {
        if (btnOn != null) btnOn.onClick.RemoveListener(SetOn);
        if (btnOff != null) btnOff.onClick.RemoveListener(SetOff);
    }

    public void Refresh()
    {
        bool on = AudioManager.Instance != null && !AudioManager.Instance.IsMuted;
        if (imgOn != null) imgOn.color = on ? selectedColor : unselectedColor;
        if (imgOff != null) imgOff.color = on ? unselectedColor : selectedColor;
    }

    private void SetOn()
    {
        AudioManager.Ensure().SetMuted(false);
        Refresh();
    }

    private void SetOff()
    {
        AudioManager.Ensure().SetMuted(true);
        Refresh();
    }
}