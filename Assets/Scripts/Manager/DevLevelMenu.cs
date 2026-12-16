using UnityEngine;

public class DevLevelMenu : MonoBehaviour
{
    [Header("Panel")]
    [SerializeField] private GameObject devPanel;      // panel kecil, inactive default
    [SerializeField] private KeyCode toggleKey = KeyCode.F4;

    [Header("Debug")]
    [SerializeField] private int foodGrantAmount = 50;

    private void Update()
    {
        if (!Application.isEditor) return;

        if (Input.GetKeyDown(toggleKey) && devPanel != null)
        {
            devPanel.SetActive(!devPanel.activeSelf);
            Debug.Log($"[DevMenu] Panel {(devPanel.activeSelf ? "DIBUKA" : "DITUTUP")}");
        }
    }

    public void GoToLevel1()
    {
        Debug.Log("[DevMenu] >> GoToLevel1 dipanggil");
        PlayLevel(0);
    }

    public void GoToLevel2()
    {
        Debug.Log("[DevMenu] >> GoToLevel2 dipanggil");
        PlayLevel(1);
    }

    private void PlayLevel(int idx)
    {
        if (GameFlowManager.Instance == null)
        {
            Debug.LogError("[DevMenu] GameFlowManager tidak ada — DevMenu hanya bisa jump level dari scene MainMenu atau Gameplay.");
            return;
        }
        GameFlowManager.Instance.PlayLevel(idx);
    }

    public void SkipToFinish()
    {
        Debug.Log("[DevMenu] >> SkipToFinish dipanggil");
        var gm = FindFirstObjectByType<GameManager>();
        if (gm == null)
        {
            Debug.LogError("[DevMenu] GameManager tidak ditemukan — kamu tidak sedang di scene Gameplay.");
            return;
        }
        gm.ReachFinish();
    }

    public void KillBird()
    {
        Debug.Log("[DevMenu] >> KillBird dipanggil");
        var bird = FindFirstObjectByType<BirdController>();
        if (bird == null)
        {
            Debug.LogError("[DevMenu] BirdController tidak ditemukan — kamu tidak sedang di scene Gameplay.");
            return;
        }
        bird.Die();
    }

    public void GrantFood()
    {
        Debug.Log($"[DevMenu] >> GrantFood (+{foodGrantAmount}) dipanggil");
        if (CollectibleManager.Instance == null)
        {
            Debug.LogError("[DevMenu] CollectibleManager belum ada — jalankan di scene Gameplay, atau tunggu sampai level dimulai.");
            return;
        }
        for (int i = 0; i < foodGrantAmount; i++) CollectibleManager.Instance.AddFood();
    }
}