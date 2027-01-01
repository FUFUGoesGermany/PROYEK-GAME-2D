using System.Collections;
using UnityEngine;
using TMPro;

public class FloatingPickupText : MonoBehaviour
{
    public static FloatingPickupText Instance;

    [Header("Prefab & Canvas")]
    [SerializeField] private TextMeshProUGUI textPrefab;  // prefab TMP UI
    [SerializeField] private Canvas targetCanvas;         // Ui Canvas scene Gameplay

    [Header("Gerak")]
    [SerializeField] private float risePixels = 90f;      // tinggi naik dalam pixel canvas
    [SerializeField] private float lifeTime = 0.8f;

    private void Awake() => Instance = this;
    private void OnDestroy() { if (Instance == this) Instance = null; }

    public static void Show(Vector3 worldPos, string msg)
    {
        if (Instance != null) Instance.Spawn(worldPos, msg);
    }

    public void Spawn(Vector3 worldPos, string msg)
    {
        if (textPrefab == null || targetCanvas == null) return;

        Camera cam = targetCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null : targetCanvas.worldCamera;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        Vector3 screen = cam.WorldToScreenPoint(worldPos);
        RectTransform canvasRect = targetCanvas.transform as RectTransform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect, screen,
                targetCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : cam,
                out Vector2 uiPos)) return;

        var txt = Instantiate(textPrefab, canvasRect);
        txt.rectTransform.anchoredPosition = uiPos;
        txt.text = msg;
        Color c = txt.color; c.a = 1f; txt.color = c;
        StartCoroutine(Animate(txt));
    }

    private IEnumerator Animate(TextMeshProUGUI txt)
    {
        float t = 0f;
        Vector2 start = txt.rectTransform.anchoredPosition;
        Color c = txt.color;

        while (t < lifeTime)
        {
            t += Time.unscaledDeltaTime;
            float k = t / lifeTime;
            txt.rectTransform.anchoredPosition = start + Vector2.up * (risePixels * k);
            c.a = 1f - k;
            txt.color = c;
            yield return null;
        }
        Destroy(txt.gameObject);
    }
}