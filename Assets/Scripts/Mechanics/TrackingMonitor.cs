using UnityEngine;

public class TrackingMonitor : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private PoseGestureController poseController;

    [Header("Simulasi (untuk testing tanpa kamera)")]
    [SerializeField] private KeyCode simulateLostKey = KeyCode.T;

    private bool isLost;

    void OnEnable()
    {
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
        if (poseController == null) poseController = FindFirstObjectByType<PoseGestureController>();
    }

    void Update()
    {
        if (gameManager == null) return;

        // Sinyal 1: simulasi developer (tahan T)
        bool simulatedLost = Input.GetKey(simulateLostKey);

        // Sinyal 2: tracking hilang SUNGGUHAN dari kamera
        // (hanya berlaku jika kamera aktif & pernah mendeteksi pose,
        //  agar tidak auto-pause di detik pertama saat kamera mulai)
        bool realLost = false;
        if (poseController != null && poseController.CameraControlEnabled)
        {
            realLost = poseController.HasEverTracked && !poseController.IsTrackingActive;
        }

        isLost = simulatedLost || realLost;

        var st = gameManager.CurrentState;

        // Tracking lost saat bermain -> auto-pause
        if (isLost && st == GameManager.GameState.Playing)
        {
            gameManager.PauseGame(GameManager.PauseReason.TrackingLost);
        }
        // Tracking pulih & pause-nya MEMANG karena tracking -> auto-resume
        // (pause manual lewat ESC tidak akan ter-resume oleh sini)
        else if (!isLost && st == GameManager.GameState.Paused
                 && gameManager.CurrentPauseReason == GameManager.PauseReason.TrackingLost)
        {
            gameManager.ResumeGame();
        }
    }
}