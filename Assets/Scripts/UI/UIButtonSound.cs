using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class UIButtonSound : MonoBehaviour
{
    [SerializeField] private AudioClip clickClip;   // isi begitu Nanda kirim SFX UI click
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

    private void Play() => AudioManager.Ensure().PlaySFX(clickClip, volume);
}