using UnityEngine;
using TMPro;

public class GameplayTimer : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameManager gameManager;
    [Tooltip("Teks timer live di HUD")]
    [SerializeField] private TextMeshProUGUI hudText;

    private float _elapsed;
    private bool _frozen;

    public float Elapsed => _elapsed;

    private void Awake()
    {
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
    }

    private void Update()
    {
        if (gameManager == null) return;

        var st = gameManager.CurrentState;

        if (st == GameManager.GameState.Playing)
        {
            _elapsed += Time.deltaTime;   // pause (timeScale 0) otomatis berhenti
            _frozen = false;
        }
        else if (!_frozen && (st == GameManager.GameState.CutsceneOutro || st == GameManager.GameState.Dead))
        {
            _frozen = true;   // berhenti TEPAT saat finish / mati
        }

        if (hudText != null)
            hudText.text = Format(_elapsed);
    }

    public static string Format(float t)
    {
        int minutes = Mathf.FloorToInt(t / 60f);
        float secs = t - minutes * 60f;
        return minutes > 0 ? $"{minutes}:{secs:04.1f}" : $"{secs:F1}s";
    }
}