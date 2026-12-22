using UnityEngine;

public class QuitGame : MonoBehaviour
{
    [Tooltip("Opsional: id panel konfirmasi di MenuManager (mis. \"quitconfirm\"). Kosongkan = langsung quit.")]
    [SerializeField] private string confirmPanelId = "";
    [SerializeField] private MenuManager menuManager;

    // Wire tombol QUIT utama ke method ini
    public void OnQuitClicked()
    {
        if (!string.IsNullOrEmpty(confirmPanelId))
        {
            if (menuManager == null) menuManager = FindFirstObjectByType<MenuManager>();
            if (menuManager != null)
            {
                menuManager.OpenExclusive(confirmPanelId);
                return;
            }
        }
        Quit();
    }

    // Wire tombol "YA, KELUAR" di panel konfirmasi ke method ini
    public void Quit()
    {
        Debug.Log("[QuitGame] Aplikasi ditutup. Save aman (auto-save OnApplicationQuit).");
        SaveSystem.Save();   // sabuk pengaman ganda sebelum keluar
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;   // biar tombol berfungsi saat tes di editor
#else
        Application.Quit();
#endif
    }

    // Wire tombol "BATAL" di panel konfirmasi ke method ini
    public void Cancel()
    {
        if (menuManager == null) menuManager = FindFirstObjectByType<MenuManager>();
        if (menuManager != null) menuManager.Back();
    }
}