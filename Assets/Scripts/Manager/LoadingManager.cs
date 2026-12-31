using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class LoadingManager : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private Image progressBar;
    [SerializeField] private TextMeshProUGUI tipText;

    [Header("Tips")]
    [SerializeField] private string[] tips;

    [Header("Durasi Layar Loading (manual)")]
    [Tooltip("Waktu MINIMUM layar loading tampil, walau scene sudah selesai load lebih dulu")]
    [SerializeField] private float minDisplayDuration = 4f;
    [Tooltip("Tambahan waktu manual (pacing/demo). 0 = tanpa tambahan")]
    [SerializeField] private float extraHold = 0f;

    [Header("Fade In dari Hitam")]
    [SerializeField] private Image fadeInOverlay;   // Image hitam fullscreen, anak terakhir Canvas Loading, alpha 1
    [SerializeField] private float fadeInDuration = 0.5f;

    private AsyncOperation _op;

    private void Start()
    {
        if (tips != null && tips.Length > 0 && tipText != null)
            tipText.text = tips[Random.Range(0, tips.Length)];

        if (fadeInOverlay != null) StartCoroutine(FadeInRoutine());

        StartCoroutine(LoadRoutine());
    }

    private IEnumerator LoadRoutine()
    {
        _op = SceneManager.LoadSceneAsync("Gameplay");
        _op.allowSceneActivation = false;   // KUNCI: scene menunggu izin kita

        float elapsed = 0f;
        float target = minDisplayDuration + extraHold;

        while (true)
        {
            elapsed += Time.unscaledDeltaTime;

            // Progress jujur dari load asli (0.9 = siap aktivasi)
            float loadProgress = Mathf.Clamp01(_op.progress / 0.9f);
            // Progress waktu = durasi minimum yang kamu setel
            float timeProgress = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, target));

            // Bar mengikuti yang LEBIH LAMBAT -> isi mulus sepanjang durasi, tidak mentok lalu diam
            float shown = Mathf.Min(loadProgress, timeProgress);
            if (progressBar != null) progressBar.fillAmount = shown;

            // Aktifkan hanya kalau load SELESAI dan durasi minimum TERPENUHI
            if (loadProgress >= 1f && timeProgress >= 1f)
            {
                if (progressBar != null) progressBar.fillAmount = 1f;
                _op.allowSceneActivation = true;
                yield break;
            }

            yield return null;
        }
    }

    private IEnumerator FadeInRoutine()
    {
        fadeInOverlay.raycastTarget = false;
        Color c = fadeInOverlay.color;
        float t = 0f;
        while (t < fadeInDuration)
        {
            t += Time.unscaledDeltaTime;
            c.a = 1f - Mathf.Clamp01(t / fadeInDuration);
            fadeInOverlay.color = c;
            yield return null;
        }
        fadeInOverlay.gameObject.SetActive(false);
    }
}