using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CalibrationManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private PoseGestureController poseController;
    [SerializeField] private GameObject calibrationPanel;
    [SerializeField] private Button startButton;
    [SerializeField] private Button skipButton;

    [Header("UI Status")]
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private TextMeshProUGUI flapCounterText;

    [Header("Settings")]
    [SerializeField] private int requiredFlaps = 3;
    [Tooltip("Dev: tombol W ikut dihitung sebagai kepak (testing tanpa kamera)")]
    [SerializeField] private bool allowKeyboardSim = true;

    private int flapCount;
    private bool calibrated;

    private void OnEnable()
    {
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
        if (poseController == null) poseController = FindFirstObjectByType<PoseGestureController>();

        if (poseController != null)
        {
            poseController.OnFlapDetected -= CountFlap;
            poseController.OnFlapDetected += CountFlap;
        }

        if (startButton != null) startButton.onClick.AddListener(StartGame);
        if (skipButton != null) skipButton.onClick.AddListener(Skip);
    }

    private void OnDisable()
    {
        if (poseController != null) poseController.OnFlapDetected -= CountFlap;
        if (startButton != null) startButton.onClick.RemoveAllListeners();
        if (skipButton != null) skipButton.onClick.RemoveAllListeners();
    }

    private void ResetCalibration()
    {
        flapCount = 0;
        calibrated = false;
        if (startButton != null) startButton.interactable = false;
        UpdateUI();
    }

    // Dipanggil event dari PoseGestureController tiap kepak terdeteksi
    private void CountFlap()
    {
        if (gameManager == null || gameManager.CurrentState != GameManager.GameState.Calibration) return;
        if (calibrated) return;

        flapCount++;
        if (flapCount >= requiredFlaps)
        {
            calibrated = true;
            if (startButton != null) startButton.interactable = true;
        }
        UpdateUI();
    }

    private void Update()
    {
        if (gameManager == null || calibrationPanel == null) return;

        bool inCalibration = gameManager.CurrentState == GameManager.GameState.Calibration;

        if (inCalibration && GameFlowManager.Instance != null && GameFlowManager.Instance.SessionCalibrated)
        {
            StartGame();
            return;
        }

        if (calibrationPanel.activeSelf != inCalibration)
        {
            calibrationPanel.SetActive(inCalibration);
            if (inCalibration) ResetCalibration(); // selalu reset tiap masuk kalibrasi
        }
        if (!inCalibration) return;

        // Simulasi dev: W dihitung sebagai kepak
        if (allowKeyboardSim && Input.GetKeyDown(KeyCode.W)) CountFlap();

        // Status kamera live
        if (statusText != null && poseController != null)
        {
            if (!poseController.CameraControlEnabled)
                statusText.text = "Mode kamera OFF (dev). Tekan W untuk simulasi kepak.";
            else if (!poseController.HasEverTracked)
                statusText.text = "Menunggu kamera... berdiri agar lengan terlihat.";
            else if (poseController.IsTrackingActive)
                statusText.text = "Kamera aktif! Kepakkan lenganmu ke depan kamera.";
            else
                statusText.text = "Tracking hilang! Kembali ke depan kamera.";
        }
    }

    private void UpdateUI()
    {
        if (flapCounterText != null)
        {
            flapCounterText.text = calibrated
                ? $"Kalibrasi selesai! ({requiredFlaps}/{requiredFlaps})"
                : $"Tes kepak: {flapCount}/{requiredFlaps}";
        }
    }

    private void StartGame() => gameManager.FinishCalibration();
    private void Skip() => gameManager.FinishCalibration();
}