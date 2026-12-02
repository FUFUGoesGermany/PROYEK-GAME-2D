using UnityEngine;
using UnityEngine.UI;

public class LevelSelectUI : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject levelSelectPanel;

    [Header("Kartu Level (Index 0 = L1, 1 = L2) - semua unlock untuk demo")]
    [SerializeField] private Button[] levelButtons;

    [Header("Routing")]
    [SerializeField] private GameFlowManager gameFlowManager;

    private void OnEnable()
    {
        if (gameFlowManager == null) gameFlowManager = GameFlowManager.Instance;

        for (int i = 0; i < levelButtons.Length; i++)
        {
            int idx = i; // tangkap index untuk closure
            levelButtons[i].onClick.RemoveAllListeners();
            levelButtons[i].onClick.AddListener(() => gameFlowManager.PlayLevel(idx));
        }
    }

    public void OpenLevelSelect()
    {
        if (menuPanel != null) menuPanel.SetActive(false);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(true);
    }

    public void BackToMenu()
    {
        if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(true);
    }
}