using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class UIButtonSound : MonoBehaviour
{
    [Tooltip("Kosongkan = pakai SFX klik default dari AudioManager")]
    [SerializeField] private AudioClip clickClip;
    [SerializeField] private float volume = 1f;
    private Button _btn;

    private void OnEnable()
    {
        _btn = GetComponent<Button>();
        _btn.onClick.AddListener(Play);
    }

    private void OnDisable()
    {
        if (_btn != null) _btn.onClick.RemoveListener(Play);
    }

    private void Play()
    {
        var am = AudioManager.Ensure();
        if (clickClip != null) am.PlaySFX(clickClip, volume);
        else am.PlayUIClick();
    }
}