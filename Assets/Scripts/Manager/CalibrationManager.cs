using UnityEngine;
using UnityEngine.UI;

public class CalibrationManager : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private GameObject calibrationPanel;
    [SerializeField] private Button startButton;
    [SerializeField] private Button skipButton;

    private void OnEnable()
    {
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
        if (startButton != null) startButton.onClick.AddListener(Finish);
        if (skipButton != null) skipButton.onClick.AddListener(Finish);
    }

    private void OnDisable()
    {
        if (startButton != null) startButton.onClick.RemoveAllListeners();
        if (skipButton != null) skipButton.onClick.RemoveAllListeners();
    }

    // Panel hanya hidup saat state Calibration
    private void Update()
    {
        if (gameManager == null || calibrationPanel == null) return;

        bool show = gameManager.CurrentState == GameManager.GameState.Calibration;
        if (calibrationPanel.activeSelf != show)
            calibrationPanel.SetActive(show);
    }

    // Blok J nanti: MULAI hanya aktif setelah tes 3 kepak lolos.
    private void Finish()
    {
        if (gameManager != null) gameManager.FinishCalibration();
    }
}