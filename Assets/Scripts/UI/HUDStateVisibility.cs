using UnityEngine;

public class HUDStateVisibility : MonoBehaviour
{
    [Tooltip("Elemen HUD yang disembunyikan saat panel muncul")]
    [SerializeField] private GameObject[] hudElements;
    [SerializeField] private GameManager gameManager;

    [SerializeField] private bool hideOnLevelComplete = true;
    [Tooltip("Centang kalau mau HUD juga rapi saat Game Over (sesuai mockup Dina)")]
    [SerializeField] private bool hideOnDead = false;

    private void Awake()
    {
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
    }

    private void Update()
    {
        if (gameManager == null) return;

        var st = gameManager.CurrentState;
        bool hide = (hideOnLevelComplete && st == GameManager.GameState.LevelComplete)
                 || (hideOnDead && st == GameManager.GameState.Dead);

        foreach (var el in hudElements)
        {
            // hanya SetActive saat benar-benar berubah, tidak spam tiap frame
            if (el != null && el.activeSelf == hide) el.SetActive(!hide);
        }
    }
}