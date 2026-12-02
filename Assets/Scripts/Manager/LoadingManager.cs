using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

public class LoadingManager : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Slider progressBar;
    [SerializeField] private TextMeshProUGUI progressText;
    [SerializeField] private TextMeshProUGUI tipsText;

    [Header("Feel")]
    [Tooltip("Durasi minimum tampilan loading biar tidak 'kedip'")]
    [SerializeField] private float minLoadingTime = 1.2f;

    [Header("Tips (acak)")]
    [SerializeField] private string[] tips = new string[]
    {
        "Kepak lengan untuk terbang!",
        "Silangkan tangan untuk tukik.",
        "Kumpulkan 3 bintang di setiap level!",
        "Kalau tracking hilang, game otomatis pause."
    };

    private void Start()
    {
        if (tipsText != null && tips.Length > 0)
            tipsText.text = tips[Random.Range(0, tips.Length)];

        StartCoroutine(LoadRoutine());
    }

    private IEnumerator LoadRoutine()
    {
        AsyncOperation op = SceneManager.LoadSceneAsync("Gameplay");
        op.allowSceneActivation = false;

        float t = 0f;
        while (!op.isDone)
        {
            t += Time.unscaledDeltaTime;

            // progress async Unity mentok di 0.9 sampai diaktifkan
            float progress = Mathf.Clamp01(op.progress / 0.9f);
            if (progressBar != null) progressBar.value = progress;
            if (progressText != null) progressText.text = $"{Mathf.RoundToInt(progress * 100)}%";

            if (progress >= 0.999f && t >= minLoadingTime)
                op.allowSceneActivation = true;

            yield return null;
        }
    }
}