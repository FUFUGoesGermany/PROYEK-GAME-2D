using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class SceneFadeTransition : MonoBehaviour
{
    [Tooltip("Image hitam fullscreen, anak TERAKHIR Canvas (paling atas), raycast OFF saat idle")]
    [SerializeField] private Image fadeOverlay;
    [SerializeField] private float fadeDuration = 0.45f;

    private bool _fading;

    private void Awake()
    {
        if (fadeOverlay != null)
        {
            fadeOverlay.color = new Color(0f, 0f, 0f, 0f);
            fadeOverlay.raycastTarget = false;
        }
    }

    public void FadeToLevel(int levelIndex)
    {
        if (_fading) return;
        _fading = true;
        StartCoroutine(FadeRoutine(levelIndex));
    }

    private IEnumerator FadeRoutine(int levelIndex)
    {
        if (fadeOverlay != null) fadeOverlay.raycastTarget = true;  // blok semua klik selama fade
        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            if (fadeOverlay != null)
                fadeOverlay.color = new Color(0f, 0f, 0f, Mathf.Clamp01(t / fadeDuration));
            yield return null;
        }

        GameFlowManager.Instance.PlayLevel(levelIndex);   // scene unload; overlay ikut pergi
    }
}