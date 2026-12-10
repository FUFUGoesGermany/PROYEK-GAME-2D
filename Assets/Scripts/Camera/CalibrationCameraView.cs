using UnityEngine;
using UnityEngine.UI;

public class CalibrationCameraView : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameManager gameManager;
    [Tooltip("RawImage di dalam CameraSlot (CalibrationCamImage)")]
    [SerializeField] private RawImage targetImage;
    [Tooltip("Kosongkan untuk auto-cari source feed di Container Panel")]
    [SerializeField] private RawImage sourceImage;

    private void Update()
    {
        if (gameManager == null || gameManager.CurrentState != GameManager.GameState.Calibration) return;

        if (sourceImage == null) sourceImage = FindFeedSource();
        if (sourceImage == null || targetImage == null) return;

        if (targetImage.texture != sourceImage.texture)
            targetImage.texture = sourceImage.texture;
        targetImage.uvRect = sourceImage.uvRect;
    }

    private RawImage FindFeedSource()
    {
        // jalur pasti: RawImage di dalam Container Panel (Main Canvas)
        var container = GameObject.Find("Container Panel");
        if (container != null)
        {
            var ri = container.GetComponentInChildren<RawImage>(true);
            if (ri != null) return ri;
        }

        // fallback: RawImage mana pun yang memegang WebCamTexture
        foreach (var other in Resources.FindObjectsOfTypeAll<RawImage>())
        {
            if (other == null || !other.gameObject.scene.isLoaded) continue;
            if (other.texture is WebCamTexture) return other;
        }
        return null;
    }
}