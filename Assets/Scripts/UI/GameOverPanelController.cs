using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameOverPanelController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameManager gameManager;

    [Header("Text")]
    [SerializeField] private TextMeshProUGUI timeText;   // "(waktu)" mockup Dina

    [Header("Bintang (3 slot)")]
    [SerializeField] private Image[] starIcons;
    [SerializeField] private Sprite starFilledSprite;
    [SerializeField] private Sprite starEmptySprite;
    [SerializeField] private float starPopDelay = 0.35f;

    [Header("Buttons")]
    [SerializeField] private Button retryButton;
    [SerializeField] private Button homeButton;

    private bool _filled;

    private void OnEnable()
    {
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
        if (retryButton != null) retryButton.onClick.AddListener(OnRetry);
        if (homeButton != null) homeButton.onClick.AddListener(OnHome);
    }

    private void OnDisable()
    {
        if (retryButton != null) retryButton.onClick.RemoveAllListeners();
        if (homeButton != null) homeButton.onClick.RemoveAllListeners();
        StopAllCoroutines();
    }

    private void Update()
    {
        if (gameManager == null) return;
        bool dead = gameManager.CurrentState == GameManager.GameState.Dead;

        if (dead && !_filled) { _filled = true; Fill(); }
        if (!dead) _filled = false;
    }

    private void Fill()
    {
        var cm = CollectibleManager.Instance;
        int stars = cm != null ? cm.StarCount : 0;   // bintang run ini saja

        var timer = FindFirstObjectByType<GameplayTimer>();
        if (timeText != null)
            timeText.text = timer != null ? GameplayTimer.Format(timer.Elapsed) : "-";

        StopAllCoroutines();
        StartCoroutine(StarRoutine(stars));
    }

    private IEnumerator StarRoutine(int stars)
    {
        // semua slot kosong dulu
        for (int i = 0; i < starIcons.Length; i++)
        {
            if (starIcons[i] == null) continue;
            starIcons[i].sprite = starEmptySprite;
            starIcons[i].rectTransform.localScale = Vector3.one;
        }

        // bintang yang sempat didapat menyala satu per satu
        for (int i = 0; i < stars && i < starIcons.Length; i++)
        {
            yield return new WaitForSecondsRealtime(starPopDelay);
            starIcons[i].sprite = starFilledSprite;

            var rt = starIcons[i].rectTransform;
            float t = 0f;
            while (t < 0.25f)
            {
                t += Time.unscaledDeltaTime;
                rt.localScale = Vector3.one * Mathf.Lerp(1.2f, 1f, Mathf.Clamp01(t / 0.25f));
                yield return null;
            }
            rt.localScale = Vector3.one;
        }
    }

    private void OnRetry() => gameManager.RetryGame();
    private void OnHome() => gameManager.GoToMenu();
}