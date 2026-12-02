using UnityEngine;
using UnityEngine.UI;

public class LevelSelectUI : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject levelSelectPanel;

    [Header("Kartu Level (index 0 = L1, 1 = L2) - semua unlock untuk demo")]
    [SerializeField] private Button[] levelButtons;
    public GameFlowManager gameFlowManager;

    private void OnEnable()
    {
        for (int i = 0; i < levelButtons.Length; i++)
        {
            int idx = i; // tangkap index untuk closure
            levelButtons[i].onClick.RemoveAllListeners();
            levelButtons[i].onClick.AddListener(() => OnLevelClicked(idx));
        }
    }

    private void OnLevelClicked(int index)
    {
        if (GameFlowManager.Instance != null)
            GameFlowManager.Instance.PlayLevel(index);
    }

    // Wire tombol "PLAY" di Main Menu ke sini
    public void OpenLevelSelect()
    {
        if (menuPanel != null) menuPanel.SetActive(false);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(true);
    }

    // Wire tombol "BACK" di Level Select ke sini
    public void BackToMenu()
    {
        if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(true);
    }
}