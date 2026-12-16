using UnityEngine;
using UnityEngine.SceneManagement;

public class GameFlowManager : MonoBehaviour
{
    public static GameFlowManager Instance { get; private set; }
    public int SelectedLevelIndex { get; private set; } = 0;
    public bool SessionCalibrated { get; set; } = false;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "MainMenu")
        {
            SessionCalibrated = false;
            Debug.Log("[GameFlowManager] Session reset di MainMenu — pengunjung baru wajib kalibrasi.");
        }
    }

    public void PlayLevel(int levelIndex)
    {
        SelectedLevelIndex = levelIndex;
        SceneManager.LoadScene("Loading");
    }

    public void BackToMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }
}