using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private string gameplaySceneName = "Gameplay";
    public void PlayLevel1() => StartLevel(0);
    public void PlayLevel2() => StartLevel(1);
    
    
    private void StartLevel(int index)
    {
        GameFlow.SelectedLevelIndex = index;
        UnityEngine.SceneManagement.SceneManager.LoadScene(GameFlow.SceneLoading);
    }   
}