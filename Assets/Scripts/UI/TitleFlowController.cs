using System.Collections;
using UnityEngine;

public class TitleFlowController : MonoBehaviour
{
    public enum FlowState { Title, Panning, Menu }

    [Header("References")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private MenuManager menuManager;
    [SerializeField] private CanvasGroup titleGroup; // wadah logo + press space

    [Header("Input")]
    [SerializeField] private KeyCode startKey = KeyCode.Space;
    [Tooltip("Untuk demo pameran: klik / tombol apa pun juga bisa mulai")]
    [SerializeField] private bool allowAnyKeyOrClick = true;

    [Header("Pan Kamera")]
    [SerializeField] private float skyY = 0f;
    [SerializeField] private bool autoMenuYFromCamera = true;
    [SerializeField] private float manualMenuY = -10.8f;
    [SerializeField] private float panDuration = 1.6f;
    [SerializeField] private AnimationCurve panCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Fade")]
    [SerializeField] private float titleFadeOut = 0.4f;

    public FlowState State { get; private set; } = FlowState.Title;

    private float _menuY;

    private void Awake()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (menuManager == null) menuManager = FindFirstObjectByType<MenuManager>();

        _menuY = autoMenuYFromCamera
            ? skyY - (2f * mainCamera.orthographicSize)   // tepat satu layar di bawah
            : manualMenuY;

        mainCamera.transform.position = new Vector3(0f, skyY, mainCamera.transform.position.z);
    }

    private void Update()
    {
        if (State != FlowState.Title) return;

        bool pressed = Input.GetKeyDown(startKey)
                    || (allowAnyKeyOrClick && (Input.anyKeyDown || Input.GetMouseButtonDown(0)));

        if (pressed) StartCoroutine(PanToMenu());
    }

    private IEnumerator PanToMenu()
    {
        State = FlowState.Panning;

        // 1) fade keluar title
        yield return Fade(titleGroup, 0f, titleFadeOut);
        if (titleGroup != null) titleGroup.gameObject.SetActive(false);

        // 2) kamera turun mulus
        Vector3 from = mainCamera.transform.position;
        Vector3 to = new Vector3(from.x, _menuY, from.z);
        float t = 0f;
        while (t < panDuration)
        {
            t += Time.unscaledDeltaTime;
            float k = panCurve.Evaluate(Mathf.Clamp01(t / panDuration));
            mainCamera.transform.position = Vector3.Lerp(from, to, k);
            yield return null;
        }
        mainCamera.transform.position = to;

        // 3) serahkan ke MenuManager
        State = FlowState.Menu;
        if (menuManager != null) menuManager.OpenExclusive("menu");
    }

    private IEnumerator Fade(CanvasGroup group, float target, float duration)
    {
        if (group == null) yield break;
        float from = group.alpha;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(from, target, Mathf.Clamp01(t / duration));
            yield return null;
        }
        group.alpha = target;
    }
}