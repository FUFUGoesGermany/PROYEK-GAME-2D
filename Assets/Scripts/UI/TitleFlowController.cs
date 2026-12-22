using System;
using System.Collections;
using UnityEngine;

public class TitleFlowController : MonoBehaviour
{
    public enum FlowState { Title, Panning, Menu }
    public FlowState State { get; private set; } = FlowState.Title;
    public event Action OnMenuArrived;

    [Header("Jalur Kamera (turun vertikal)")]
    [Tooltip("Titik Y kamera saat main menu (X & Z kamera dipertahankan)")]
    [SerializeField] private Transform menuCamPoint;
    [SerializeField] private float panFallbackDistance = 10f;
    [SerializeField] private float panDuration = 1.2f;
    [SerializeField] private AnimationCurve panCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Title UI (di dalam Canvas)")]
    [Tooltip("Root logo besar + Press SPACE; di-fade-out saat accept")]
    [SerializeField] private GameObject titleRoot;
    [SerializeField] private float titleFadeOut = 0.35f;

    [Header("Feedback")]
    [Tooltip("Opsional: whoosh transisi. Kosong = pakai SFX klik default")]
    [SerializeField] private AudioClip acceptClip;

    private Camera _cam;
    private bool _accepted;

    private void Awake()
    {
        _cam = Camera.main;
        State = FlowState.Title;
    }

    private void Update()
    {
        if (State != FlowState.Title || _accepted) return;

        // FIX: HANYA Space atau klik kiri. Tombol lain tidak boleh melanjutkan.
        bool accept = Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);
        if (!accept) return;

        _accepted = true;

        var am = AudioManager.Ensure();
        if (acceptClip != null) am.PlaySFX(acceptClip);
        else am.PlayUIClick();

        StartCoroutine(PanRoutine());
    }

    private IEnumerator PanRoutine()
    {
        State = FlowState.Panning;

        if (titleRoot != null)
        {
            var cg = titleRoot.GetComponent<CanvasGroup>();
            if (cg == null) cg = titleRoot.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            StartCoroutine(FadeOutTitle(cg));
        }

        Vector3 from = _cam.transform.position;
        Vector3 to = (menuCamPoint != null)
            ? new Vector3(from.x, menuCamPoint.position.y, from.z)
            : from + Vector3.down * panFallbackDistance;

        float t = 0f;
        while (t < panDuration)
        {
            t += Time.unscaledDeltaTime;
            float k = panCurve.Evaluate(Mathf.Clamp01(t / panDuration));
            _cam.transform.position = Vector3.Lerp(from, to, k);
            yield return null;
        }
        _cam.transform.position = to;

        State = FlowState.Menu;
        OnMenuArrived?.Invoke();   // MenuReveal & MainMenuBGM mendengarkan ini
    }

    private IEnumerator FadeOutTitle(CanvasGroup cg)
    {
        float t = 0f;
        while (t < titleFadeOut)
        {
            t += Time.unscaledDeltaTime;
            cg.alpha = 1f - Mathf.Clamp01(t / titleFadeOut);
            yield return null;
        }
        cg.alpha = 0f;
        titleRoot.SetActive(false);
    }
}