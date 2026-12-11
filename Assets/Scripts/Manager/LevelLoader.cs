using UnityEngine;

public class LevelLoader : MonoBehaviour
{
    [Tooltip("Index 0 = Level 1, 1 = Level 2 (sesuai GameFlowManager.SelectedLevelIndex)")]
    [SerializeField] private GameObject[] levelRoots;

    private void Start()
    {
        // Play langsung di editor (tanpa lewat MainMenu) -> biarkan susunan editor apa adanya
        if (GameFlowManager.Instance == null)
        {
            Debug.Log("[LevelLoader] GameFlowManager tidak ada (play langsung di editor) - pakai layout aktif di editor.");
            return;
        }

        int idx = GameFlowManager.Instance.SelectedLevelIndex;
        idx = Mathf.Clamp(idx, 0, levelRoots.Length - 1);

        for (int i = 0; i < levelRoots.Length; i++)
        {
            if (levelRoots[i] != null) levelRoots[i].SetActive(i == idx);
        }
    }
}