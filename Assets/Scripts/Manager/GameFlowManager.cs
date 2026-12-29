using UnityEngine;
using UnityEngine.SceneManagement;

public class GameFlowManager : MonoBehaviour
{
    public static GameFlowManager Instance { get; private set; }
    public int SelectedLevelIndex { get; private set; } = 0;
    public bool SessionCalibrated { get; set; } = false;

    [Header("Booth Mode (Testing Days)")]
    [Tooltip("Build pameran: makanan pengunjung selalu diisi ulang tiap kembali ke menu")]
    [SerializeField] private bool boothMode = false;
    [SerializeField] private int boothFood = 999;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        ApplyBoothTopUp();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "MainMenu")
        {
            SessionCalibrated = false;
            Debug.Log("[GameFlowManager] Session reset di MainMenu — pengunjung baru wajib kalibrasi.");
        }
        if (scene.name == "MainMenu")
        {
            SessionCalibrated = false;
            ApplyBoothTopUp();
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

    private void ApplyBoothTopUp()
    {
        if (!boothMode) return;
        if (SaveSystem.Data.food < boothFood)
        {
            SaveSystem.Data.food = boothFood;
            SaveSystem.Save();
            Debug.Log($"[BoothMode] Makanan pengunjung diisi ke {boothFood}.");
        }
    }
}