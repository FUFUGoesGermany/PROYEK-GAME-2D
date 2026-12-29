using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LevelCompletePanelController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameManager gameManager;

    [Header("Bintang (3 slot)")]
    [SerializeField] private Image[] starIcons;
    [SerializeField] private float starPopDelay = 0.35f;

    [Header("Star Sprites (child slice dari sheet)")]
    [SerializeField] private Sprite starFilledSprite;
    [SerializeField] private Sprite starEmptySprite;
    [SerializeField] private Sprite[] starFilledPopFrames;

    [Header("Text")]
    [SerializeField] private TextMeshProUGUI foodEarnedText;  // makanan level ini saja
    [SerializeField] private TextMeshProUGUI photoboothText;

    [Header("Buttons")]
    [SerializeField] private Button retryButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button menuButton;   // tombol home (posisimu kini kiri-atas)

    [Header("Level")]
    [SerializeField] private int totalLevels = 2;

    private bool _wasLevelComplete;

    private void OnEnable()
    {
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
        if (retryButton != null) retryButton.onClick.AddListener(OnRetry);
        if (nextButton != null) nextButton.onClick.AddListener(OnNext);
        if (menuButton != null) menuButton.onClick.AddListener(OnMenu);
    }

    private void OnDisable()
    {
        if (retryButton != null) retryButton.onClick.RemoveAllListeners();
        if (nextButton != null) nextButton.onClick.RemoveAllListeners();
        if (menuButton != null) menuButton.onClick.RemoveAllListeners();
        StopAllCoroutines();
    }

    private void Update()
    {
        if (gameManager == null) return;
        bool lc = gameManager.CurrentState == GameManager.GameState.LevelComplete;
        if (lc && !_wasLevelComplete) Fill();
        _wasLevelComplete = lc;
    }

    private void Fill()
    {
        var cm = CollectibleManager.Instance;
        int stars = cm != null ? cm.StarCount : 0;
        int levelIdx = GameFlowManager.Instance != null ? GameFlowManager.Instance.SelectedLevelIndex : 0;

        SaveSystem.SubmitStars(levelIdx, stars);

        // FOOD EARNED PER LEVEL — bukan total dompet
        int foodEarned = cm != null ? cm.FoodThisLevel : 0;
        if (foodEarnedText != null) foodEarnedText.text = $"+{foodEarned}";

        if (photoboothText != null)
        {
            bool unlock = stars >= 3;
            photoboothText.gameObject.SetActive(unlock);
            if (unlock) photoboothText.text = "3 bintang dalam 1 sesi! Photobooth terbuka!";
        }

        // Next hanya ada kalau masih ada level setelah ini
        if (nextButton != null)
            nextButton.gameObject.SetActive(levelIdx + 1 < totalLevels);

        StopAllCoroutines();
        StartCoroutine(StarRoutine(stars));
    }

    private IEnumerator StarRoutine(int stars)
    {
        for (int i = 0; i < starIcons.Length; i++)
        {
            if (starIcons[i] == null) continue;
            starIcons[i].sprite = starEmptySprite;
            starIcons[i].color = Color.white;
            starIcons[i].rectTransform.localScale = Vector3.one;
        }

        for (int i = 0; i < stars && i < starIcons.Length; i++)
        {
            yield return new WaitForSecondsRealtime(starPopDelay);
            var rt = starIcons[i].rectTransform;

            if (starFilledPopFrames != null && starFilledPopFrames.Length > 0)
            {
                foreach (var f in starFilledPopFrames)
                {
                    if (f == null) continue;
                    starIcons[i].sprite = f;
                    rt.localScale = Vector3.one * 1.15f;
                    yield return new WaitForSecondsRealtime(0.07f);
                }
            }

            starIcons[i].sprite = starFilledSprite;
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
    private void OnMenu() => gameManager.GoToMenu();
    private void OnNext()
    {
        var gfm = GameFlowManager.Instance;
        if (gfm == null)
        {
            // Fallback: lahirkan GameFlowManager kalau tidak ada (mis. Play langsung dari scene Gameplay)
            var go = new GameObject("GameFlowManager");
            gfm = go.AddComponent<GameFlowManager>();
            Debug.LogWarning("[LevelComplete] GameFlowManager tidak ada -> dibuat fallback untuk testing.");
        }

        int nextIdx = gfm.SelectedLevelIndex + 1;
        Debug.Log($"[LevelComplete] Next -> level index {nextIdx}");
        gfm.PlayLevel(nextIdx);
    }
}