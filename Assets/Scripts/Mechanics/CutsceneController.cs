using System;
using System.Collections;
using UnityEngine;

public enum IntroStyle { AriseDiagonal, FlyInFromLeft }
public enum OutroStyle { WindowExit, SkyAscent }

[Serializable]
public class LevelCutsceneConfig
{
    [Header("Style")]
    public IntroStyle introStyle = IntroStyle.AriseDiagonal;
    public OutroStyle outroStyle = OutroStyle.WindowExit;

    [Header("Borders (set per level di scene)")]
    public Transform introBorder;
    [Tooltip("Opsional; kosong = posisi spawn bird")]
    public Transform introEndTarget;
    public Transform outroBorder;
    [Tooltip("Dipakai hanya oleh WindowExit")]
    public Transform outroCameraAnchor;

    [Header("Intro")]
    public float introCloseUpSize = 2.5f;
    public float introNormalSize = 5.4f;
    public float introDuration = 2.2f;
    public float introSettleDuration = 0.4f;

    [Header("Outro")]
    public float outroCloseUpSize = 2.5f;
    public float outroCamMoveDuration = 0.6f;
    public float outroFlySpeed = 5f;
    public float outroTargetY = 1.5f;
    public float outroClimbRate = 2.5f;
    public float outroEndBeat = 0.5f;
    [Tooltip("SkyAscent: kecepatan Fufu naik")]
    public float ascentSpeed = 4f;
}

public class CutsceneController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BirdController bird;
    [SerializeField] private Camera mainCamera;

    [Header("Konfigurasi per level (index = SelectedLevelIndex)")]
    [SerializeField] private LevelCutsceneConfig[] levelConfigs;

    [Header("Kurva & Fufu (global)")]
    [SerializeField] private AnimationCurve riseCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private float flapInterval = 0.28f;

    private Coroutine _activeRoutine;

    private void Awake()
    {
        if (bird == null) bird = FindFirstObjectByType<BirdController>();
        if (mainCamera == null) mainCamera = Camera.main;
    }

    private LevelCutsceneConfig Config
    {
        get
        {
            if (levelConfigs == null || levelConfigs.Length == 0) return null;
            int idx = GameFlowManager.Instance != null ? GameFlowManager.Instance.SelectedLevelIndex : 0;
            idx = Mathf.Clamp(idx, 0, levelConfigs.Length - 1);
            return levelConfigs[idx];
        }
    }

    private bool SkipPressed() => Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);

    public void PlayIntro(Action onComplete)
    {
        if (_activeRoutine != null) StopCoroutine(_activeRoutine);
        var cfg = Config;
        if (cfg == null) { onComplete?.Invoke(); return; }
        _activeRoutine = StartCoroutine(
            cfg.introStyle == IntroStyle.FlyInFromLeft ? IntroFlyIn(cfg, onComplete) : IntroArise(cfg, onComplete));
    }

    public void PlayOutro(Action onComplete)
    {
        if (_activeRoutine != null) StopCoroutine(_activeRoutine);
        var cfg = Config;
        if (cfg == null) { onComplete?.Invoke(); return; }
        _activeRoutine = StartCoroutine(
            cfg.outroStyle == OutroStyle.SkyAscent ? OutroSkyAscent(cfg, onComplete) : OutroWindowExit(cfg, onComplete));
    }

    // ========== INTRO A: ARISE DIAGONAL (L1) ==========
    private IEnumerator IntroArise(LevelCutsceneConfig cfg, Action onComplete)
    {
        var camFollow = mainCamera.GetComponent<CameraFollow>();
        var confiner = mainCamera.GetComponent<CameraConfiner>();
        if (camFollow != null) camFollow.SetFrozen(true);
        if (confiner != null) confiner.SetXLocked(false);

        Vector3 endPos = cfg.introEndTarget != null ? cfg.introEndTarget.position : bird.transform.position;
        Vector3 startPos = cfg.introBorder != null ? cfg.introBorder.position : endPos + Vector3.down * 9f;

        bird.SetBirdKinematic(true);
        bird.transform.position = startPos;

        float camZ = mainCamera.transform.position.z;
        Vector3 camHome = mainCamera.transform.position;
        mainCamera.transform.position = new Vector3(startPos.x, startPos.y, camZ);
        mainCamera.orthographicSize = cfg.introCloseUpSize;

        float t = 0f, flapTimer = 0f;
        bool skipped = false;
        while (t < cfg.introDuration)
        {
            t += Time.unscaledDeltaTime;
            float eased = riseCurve.Evaluate(Mathf.Clamp01(t / cfg.introDuration));
            bird.transform.position = Vector3.Lerp(startPos, endPos, eased);
            mainCamera.transform.position = new Vector3(mainCamera.transform.position.x, bird.transform.position.y, camZ);
            mainCamera.orthographicSize = Mathf.Lerp(cfg.introCloseUpSize, cfg.introNormalSize, eased);

            flapTimer += Time.unscaledDeltaTime;
            if (flapTimer >= flapInterval) { flapTimer = 0f; bird.TriggerFlapVisual(); }
            if (SkipPressed()) { skipped = true; break; }
            yield return null;
        }

        bird.transform.position = endPos;

        if (!skipped && cfg.introSettleDuration > 0f)
        {
            Vector3 camFrom = mainCamera.transform.position;
            float orthoFrom = mainCamera.orthographicSize;
            float s = 0f;
            while (s < cfg.introSettleDuration)
            {
                s += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(s / cfg.introSettleDuration);
                mainCamera.transform.position = Vector3.Lerp(camFrom, new Vector3(camHome.x, endPos.y, camZ), k);
                mainCamera.orthographicSize = Mathf.Lerp(orthoFrom, cfg.introNormalSize, k);
                yield return null;
            }
        }

        mainCamera.transform.position = new Vector3(camHome.x, endPos.y, camZ);
        mainCamera.orthographicSize = cfg.introNormalSize;
        if (confiner != null) confiner.SetXLocked(true);
        if (camFollow != null) camFollow.SetFrozen(false);
        Done(onComplete);
    }

    // ========== INTRO B: FLY-IN DARI KIRI, KAMERA STAY (L2) ==========
    private IEnumerator IntroFlyIn(LevelCutsceneConfig cfg, Action onComplete)
    {
        var camFollow = mainCamera.GetComponent<CameraFollow>();
        if (camFollow != null) camFollow.SetFrozen(true);
        // Confiner TIDAK dilepas: kamera tetap di framing rumah sepanjang intro

        Vector3 endPos = cfg.introEndTarget != null ? cfg.introEndTarget.position : bird.transform.position;
        Vector3 startPos = cfg.introBorder != null ? cfg.introBorder.position : endPos + Vector3.left * 14f;

        bird.SetBirdKinematic(true);
        bird.transform.position = startPos;

        float t = 0f, flapTimer = 0f;
        while (t < cfg.introDuration)
        {
            t += Time.unscaledDeltaTime;
            float eased = riseCurve.Evaluate(Mathf.Clamp01(t / cfg.introDuration));
            bird.transform.position = Vector3.Lerp(startPos, endPos, eased);

            flapTimer += Time.unscaledDeltaTime;
            if (flapTimer >= flapInterval) { flapTimer = 0f; bird.TriggerFlapVisual(); }
            if (SkipPressed()) break;
            yield return null;
        }

        bird.transform.position = endPos;
        if (camFollow != null) camFollow.SetFrozen(false);
        Done(onComplete);
    }

    // ========== OUTRO A: WINDOW EXIT (L1) ==========
    private IEnumerator OutroWindowExit(LevelCutsceneConfig cfg, Action onComplete)
    {
        var camFollow = mainCamera.GetComponent<CameraFollow>();
        var confiner = mainCamera.GetComponent<CameraConfiner>();
        if (camFollow != null) camFollow.SetFrozen(true);
        if (confiner != null) confiner.SetXLocked(false);

        float camZ = mainCamera.transform.position.z;
        Vector3 camFrom = mainCamera.transform.position;
        float orthoFrom = mainCamera.orthographicSize;
        Vector3 camTarget = cfg.outroCameraAnchor != null
            ? new Vector3(cfg.outroCameraAnchor.position.x, cfg.outroCameraAnchor.position.y, camZ)
            : camFrom;

        bird.SetBirdKinematic(false);
        bird.SetGhostForOutro(true);

        float targetX = cfg.outroBorder != null ? cfg.outroBorder.position.x : camTarget.x + 15f;
        float flapTimer = 0f;
        bool skipped = false, done = false;
        float total = 0f;

        float t = 0f;
        while (t < cfg.outroCamMoveDuration)
        {
            t += Time.unscaledDeltaTime;
            total += Time.unscaledDeltaTime;
            float k = EaseOutCubic(Mathf.Clamp01(t / cfg.outroCamMoveDuration));
            mainCamera.transform.position = Vector3.Lerp(camFrom, camTarget, k);
            mainCamera.orthographicSize = Mathf.Lerp(orthoFrom, cfg.outroCloseUpSize, k);

            FlyStep(cfg, ref flapTimer, true);
            if (BirdPassedX(targetX)) { done = true; break; }
            if (SkipPressed()) { skipped = true; break; }
            yield return null;
        }

        mainCamera.transform.position = camTarget;
        mainCamera.orthographicSize = cfg.outroCloseUpSize;

        while (!done && !skipped)
        {
            total += Time.unscaledDeltaTime;
            FlyStep(cfg, ref flapTimer, true);
            if (BirdPassedX(targetX) || total >= 6f) { done = true; break; }
            if (SkipPressed()) { skipped = true; break; }
            yield return null;
        }

        if (!skipped && cfg.outroEndBeat > 0f)
            yield return new WaitForSecondsRealtime(cfg.outroEndBeat);

        bird.transform.position = new Vector3(bird.transform.position.x + 5f, bird.transform.position.y, 0f);
        mainCamera.transform.position = camTarget;
        mainCamera.orthographicSize = cfg.outroCloseUpSize;
        Done(onComplete);
    }

    // ========== OUTRO B: SKY ASCENT (L2) ==========
    private IEnumerator OutroSkyAscent(LevelCutsceneConfig cfg, Action onComplete)
    {
        var camFollow = mainCamera.GetComponent<CameraFollow>();
        if (camFollow != null) camFollow.SetFrozen(true);
        // X tetap terkunci di home; Y kita ikuti burung naik (confiner menahan di batas langit BG)

        bird.SetBirdKinematic(false);
        bird.SetGhostForOutro(true);

        // zoom-in singkat: pamitan close-up
        float orthoFrom = mainCamera.orthographicSize;
        float tz = 0f;
        while (tz < 0.3f)
        {
            tz += Time.unscaledDeltaTime;
            mainCamera.orthographicSize = Mathf.Lerp(orthoFrom, cfg.outroCloseUpSize, tz / 0.3f);
            yield return null;
        }

        float camZ = mainCamera.transform.position.z;
        float startY = bird.transform.position.y;
        float flapTimer = 0f;
        bool skipped = false;

        while (true)
        {
            // Fufu naik, sedikit miring ke kanan biar dinamis
            Vector3 p = bird.transform.position;
            p.y += cfg.ascentSpeed * Time.unscaledDeltaTime;
            p.x += cfg.outroFlySpeed * 0.3f * Time.unscaledDeltaTime;
            bird.transform.position = p;

            // Kamera mengikuti naik; zoom-out perlahan = reveal skyline
            mainCamera.transform.position = new Vector3(mainCamera.transform.position.x, p.y, camZ);
            float k = Mathf.Clamp01((p.y - startY) / 6f);
            mainCamera.orthographicSize = Mathf.Lerp(cfg.outroCloseUpSize, cfg.introNormalSize, k);

            flapTimer += Time.unscaledDeltaTime;
            if (flapTimer >= flapInterval) { flapTimer = 0f; bird.Flap(); }

            bool passedBorder = cfg.outroBorder != null && p.y >= cfg.outroBorder.position.y;
            bool passedFrame = p.y > mainCamera.transform.position.y + mainCamera.orthographicSize;
            if (passedBorder || passedFrame) break;
            if (SkipPressed()) { skipped = true; break; }
            yield return null;
        }

        if (!skipped && cfg.outroEndBeat > 0f)
            yield return new WaitForSecondsRealtime(cfg.outroEndBeat);

        // Kamera tetap tinggi di langit selama panel = closure "dia bebas di atas sana"
        Done(onComplete);
    }

    private void FlyStep(LevelCutsceneConfig cfg, ref float flapTimer, bool horizontal)
    {
        float dt = Time.unscaledDeltaTime;
        Vector3 pos = bird.transform.position;
        pos.x += cfg.outroFlySpeed * dt;
        pos.y = Mathf.MoveTowards(pos.y, cfg.outroTargetY, cfg.outroClimbRate * dt);
        bird.transform.position = pos;

        flapTimer += dt;
        if (flapTimer >= flapInterval) { flapTimer = 0f; bird.Flap(); }
    }

    private bool BirdPassedX(float targetX) => bird.transform.position.x >= targetX;

    private void Done(Action onComplete)
    {
        _activeRoutine = null;
        onComplete?.Invoke();
    }

    private static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);
}