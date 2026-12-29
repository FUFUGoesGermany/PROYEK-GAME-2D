using UnityEngine;

// Jalan lebih dulu dari script lain agar root level benar sejak awal
[DefaultExecutionOrder(-100)]
public class LevelLoader : MonoBehaviour
{
    [Tooltip("Urutan root: element 0 = Level_1, element 1 = Level_2, dst.")]
    [SerializeField] private GameObject[] levelRoots;

    private void Awake()
    {
        int idx = GameFlowManager.Instance != null ? GameFlowManager.Instance.SelectedLevelIndex : 0;
        Debug.Log($"[LevelLoader] Awake membaca index: {idx}");
        Apply(idx);
    }

    public void Apply(int idx)
    {
        if (levelRoots == null || levelRoots.Length == 0)
        {
            Debug.LogError("[LevelLoader] levelRoots KOSONG! Drag Level_1 & Level_2 ke array.");
            return;
        }
        idx = Mathf.Clamp(idx, 0, levelRoots.Length - 1);

        for (int i = 0; i < levelRoots.Length; i++)
        {
            if (levelRoots[i] != null)
                levelRoots[i].SetActive(i == idx);   // yang lain PASTI mati
        }
        Debug.Log($"[LevelLoader] Level aktif: {idx + 1}");
    }
}