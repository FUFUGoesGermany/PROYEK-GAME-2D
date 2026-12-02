using UnityEngine;
using UnityEngine.SceneManagement;

public class GameFlowManager : MonoBehaviour
{
    public static GameFlowManager Instance { get; private set; }

    public int SelectedLevelIndex { get; private set; } = 0;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // Dipanggil kartu level di Level Select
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