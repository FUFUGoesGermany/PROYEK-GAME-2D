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
    [SerializeField] private Color starEarnedColor = new Color(1f, 0.85f, 0.1f, 1f);
    [SerializeField] private Color starEmptyColor = new Color(0.35f, 0.35f, 0.35f, 0.6f);
    [SerializeField] private float starPopDelay = 0.35f;

    [Header("Text")]
    [SerializeField] private TextMeshProUGUI foodEarnedText;   // "+X"
    [SerializeField] private TextMeshProUGUI foodTotalText;   // "Total: Y"
    [SerializeField] private TextMeshProUGUI photoboothText;  // notifikasi unlock

    [Header("Buttons")]
    [SerializeField] private Button retryButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button menuButton;

    [Header("Level")]
    [SerializeField] private int totalLevels = 2;

    private int _foodAtLevelStart;
    private bool _playingSnapshotTaken;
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

        // Snapshot makanan di frame Playing pertama -> untuk hitung "+X level ini"
        if (!_playingSnapshotTaken && gameManager.CurrentState == GameManager.GameState.Playing)
        {
            _playingSnapshotTaken = true;
            _foodAtLevelStart = CollectibleManager.Instance != null ? CollectibleManager.Instance.FoodTotal : 0;
        }

        bool lc = gameManager.CurrentState == GameManager.GameState.LevelComplete;
        if (lc && !_wasLevelComplete) Fill();
        _wasLevelComplete = lc;
    }

    private void Fill()
    {
        var cm = CollectibleManager.Instance;
        int stars = cm != null ? cm.StarCount : 0;
        int foodTotal = cm != null ? cm.FoodTotal : 0;
        int foodEarned = Mathf.Max(0, foodTotal - _foodAtLevelStart);

        if (foodEarnedText != null) foodEarnedText.text = $"+{foodEarned}";
        if (foodTotalText != null) foodTotalText.text = $"Total: {foodTotal}";

        if (photoboothText != null)
        {
            bool unlock = stars >= 3;
            photoboothText.gameObject.SetActive(unlock);
            if (unlock) photoboothText.text = "3 bintang dalam 1 sesi! Photobooth terbuka!";
        }

        // Tombol Next hanya muncul kalau masih ada level setelah ini
        if (nextButton != null && GameFlowManager.Instance != null)
            nextButton.gameObject.SetActive(GameFlowManager.Instance.SelectedLevelIndex + 1 < totalLevels);

        StopAllCoroutines();
        StartCoroutine(StarRoutine(stars));
    }

    private IEnumerator StarRoutine(int stars)
    {
        // reset semua slot: redup & ukuran normal
        for (int i = 0; i < starIcons.Length; i++)
        {
            if (starIcons[i] == null) continue;
            starIcons[i].color = starEmptyColor;
            starIcons[i].rectTransform.localScale = Vector3.one;
        }

        // nyalakan satu per satu dengan animasi pop
        for (int i = 0; i < stars && i < starIcons.Length; i++)
        {
            yield return new WaitForSecondsRealtime(starPopDelay);
            starIcons[i].color = starEarnedColor;

            var rt = starIcons[i].rectTransform;
            float t = 0f;
            while (t < 0.25f)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / 0.25f);
                rt.localScale = Vector3.one * Mathf.Lerp(0.4f, 1.2f, k);
                yield return null;
            }
            rt.localScale = Vector3.one;
        }
    }

    private void OnRetry() => gameManager.RetryGame();
    private void OnMenu() => gameManager.GoToMenu();
    private void OnNext()
    {
        if (GameFlowManager.Instance != null)
            GameFlowManager.Instance.PlayLevel(GameFlowManager.Instance.SelectedLevelIndex + 1);
    }
}