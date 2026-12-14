using UnityEngine;

public class MenuUISound : MonoBehaviour
{
    [SerializeField] private MenuManager menuManager;
    [SerializeField] private AudioClip panelOpenClip;
    [SerializeField] private AudioClip panelCloseClip;

    private void OnEnable()
    {
        if (menuManager == null) menuManager = FindFirstObjectByType<MenuManager>();
        if (menuManager != null) menuManager.OnPanelChanged += Handle;
    }

    private void OnDisable()
    {
        if (menuManager != null) menuManager.OnPanelChanged -= Handle;
    }

    private void Handle(string id, bool shown)
    {
        AudioManager.Ensure().PlaySFX(shown ? panelOpenClip : panelCloseClip);
    }
}