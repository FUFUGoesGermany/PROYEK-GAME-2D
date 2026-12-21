using System;
using System.Collections;
using UnityEngine;

public class CutsceneController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BirdController bird;
    [SerializeField] private Camera mainCamera;

    [Header("Border Transforms (set manual di scene)")]
    [Tooltip("Titik MULAI Fufu saat intro (kiri-bawah spawn)")]
    [SerializeField] private Transform introBorder;
    [Tooltip("Batas X lolos Fufu saat outro (tepat di kanan jendela)")]
    [SerializeField] private Transform outroBorder;
    [Tooltip("OPSIONAL target akhir intro (kosongkan = posisi spawn bird)")]
    [SerializeField] private Transform introEndTarget;
    [Tooltip("Posisi kamera TERKUNCI saat outro = framing jendela")]
    [SerializeField] private Transform outroCameraAnchor;

    [Header("Intro: arise diagonal")]
    [SerializeField] private float introStartYOffset = -9f;
    [SerializeField] private float introDuration = 2.4f;
    [SerializeField] private AnimationCurve introRiseCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private float introCloseUpSize = 2.5f;
    [SerializeField] private float introNormalSize = 5.4f;
    [SerializeField] private float introSettleDuration = 0.4f;

    [Header("Outro: window exit")]
    [Tooltip("Ortho kamera saat terkunci di jendela")]
    [SerializeField] private float outroFinalSize = 5.4f;
    [Tooltip("Durasi kamera glide ke framing jendela")]
    [SerializeField] private float outroCamMoveDuration = 0.6f;
    [Tooltip("Kecepatan Fufu terbang ke kanan (unit/dtk; screen speed = ini + scroll)")]
    [SerializeField] private float outroFlySpeed = 5f;
    [Tooltip("Tinggi tujuan Fufu saat keluar (samakan dengan tinggi jendela)")]
    [SerializeField] private float outroTargetY = 1.5f;
    [SerializeField] private float outroClimbRate = 2.5f;
    [Tooltip("Jeda tenang setelah Fufu lolos jendela")]
    [SerializeField] private float outroEndBeat = 0.5f;
    [SerializeField] private float outroMaxDuration = 6f;

    [Header("Fufu")]
    [SerializeField] private float flapInterval = 0.28f;

    private Coroutine _activeRoutine;

    private void Awake()
    {
        if (bird == null) bird = FindFirstObjectByType<BirdController>();
        if (mainCamera == null) mainCamera = Camera.main;
    }

    public void PlayIntro(Action onComplete)
    {
        if (_activeRoutine != null) StopCoroutine(_activeRoutine);
        _activeRoutine = StartCoroutine(IntroRoutine(onComplete));
    }

    public void PlayOutro(Action onComplete)
    {
        if (_activeRoutine != null) StopCoroutine(_activeRoutine);
        _activeRoutine = StartCoroutine(OutroRoutine(onComplete));
    }

    // ============ INTRO v3 (tidak berubah) ============
    private IEnumerator IntroRoutine(Action onComplete)
    {
        if (bird == null || mainCamera == null) { onComplete?.Invoke(); yield break; }

        var camFollow = mainCamera.GetComponent<CameraFollow>();
        var confiner = mainCamera.GetComponent<CameraConfiner>();
        if (camFollow != null) camFollow.SetFrozen(true);
        if (confiner != null) confiner.SetXLocked(false);

        Vector3 endPos = (introEndTarget != null) ? introEndTarget.position : bird.transform.position;
        Vector3 startPos = (introBorder != null)
            ? introBorder.position
            : new Vector3(endPos.x, endPos.y + introStartYOffset, endPos.z);

        bird.SetBirdKinematic(true);
        bird.transform.position = startPos;

        float camZ = mainCamera.transform.position.z;
        Vector3 camHome = mainCamera.transform.position;

        mainCamera.transform.position = new Vector3(startPos.x, startPos.y, camZ);
        mainCamera.orthographicSize = introCloseUpSize;

        float t = 0f;
        float flapTimer = 0f;
        bool skipped = false;

        while (t < introDuration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / introDuration);
            float eased = introRiseCurve.Evaluate(k);

            bird.transform.position = Vector3.Lerp(startPos, endPos, eased);
            mainCamera.transform.position = new Vector3(mainCamera.transform.position.x, bird.transform.position.y, camZ);
            mainCamera.orthographicSize = Mathf.Lerp(introCloseUpSize, introNormalSize, eased);

            flapTimer += Time.unscaledDeltaTime;
            if (flapTimer >= flapInterval) { flapTimer = 0f; bird.TriggerFlapVisual(); }

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)) { skipped = true; break; }
            yield return null;
        }

        bird.transform.position = endPos;

        if (!skipped && introSettleDuration > 0f)
        {
            Vector3 camFrom = mainCamera.transform.position;
            float orthoFrom = mainCamera.orthographicSize;
            float s = 0f;
            while (s < introSettleDuration)
            {
                s += Time.unscaledDeltaTime;
                float k2 = Mathf.Clamp01(s / introSettleDuration);
                mainCamera.transform.position = Vector3.Lerp(camFrom, new Vector3(camHome.x, endPos.y, camZ), k2);
                mainCamera.orthographicSize = Mathf.Lerp(orthoFrom, introNormalSize, k2);
                yield return null;
            }
        }

        mainCamera.transform.position = new Vector3(camHome.x, endPos.y, camZ);
        mainCamera.orthographicSize = introNormalSize;

        if (confiner != null) confiner.SetXLocked(true);
        if (camFollow != null) camFollow.SetFrozen(false);

        _activeRoutine = null;
        onComplete?.Invoke();
    }

    // ============ OUTRO v4: kamera terkunci di jendela, Fufu keluar melewatinya ============
    private IEnumerator OutroRoutine(Action onComplete)
    {
        if (bird == null || mainCamera == null) { onComplete?.Invoke(); yield break; }

        var camFollow = mainCamera.GetComponent<CameraFollow>();
        var confiner = mainCamera.GetComponent<CameraConfiner>();
        if (camFollow != null) camFollow.SetFrozen(true);
        if (confiner != null) confiner.SetXLocked(false);

        float camZ = mainCamera.transform.position.z;
        Vector3 camFrom = mainCamera.transform.position;
        float orthoFrom = mainCamera.orthographicSize;

        Vector3 camTarget = (outroCameraAnchor != null)
            ? new Vector3(outroCameraAnchor.position.x, outroCameraAnchor.position.y, camZ)
            : camFrom;
        float orthoTarget = outroFinalSize;

        bird.SetBirdKinematic(false);
        bird.SetGhostForOutro(true);

        float targetX = (outroBorder != null) ? outroBorder.position.x : float.MaxValue;
        Debug.Log($"[Outro] mulai: bird.x={bird.transform.position.x:F2} | targetX={(outroBorder != null ? targetX.ToString("F2") : "viewport-exit")}");

        float flapTimer = 0f;
        bool skipped = false;
        bool done = false;
        float total = 0f;

        // Beat 1: kamera glide ke framing jendela
        float t = 0f;
        while (t < outroCamMoveDuration)
        {
            t += Time.unscaledDeltaTime;
            total += Time.unscaledDeltaTime;
            float k = EaseOutCubic(Mathf.Clamp01(t / outroCamMoveDuration));
            mainCamera.transform.position = Vector3.Lerp(camFrom, camTarget, k);
            mainCamera.orthographicSize = Mathf.Lerp(orthoFrom, orthoTarget, k);

            FlyBirdStep(ref flapTimer);
            if (CheckOutroEnd(targetX)) { done = true; break; }
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)) { skipped = true; break; }
            yield return null;
        }

        // Beat 2: kamera TERKUNCI di jendela; Fufu melintasi dan keluar
        mainCamera.transform.position = camTarget;
        mainCamera.orthographicSize = orthoTarget;

        while (!done && !skipped)
        {
            total += Time.unscaledDeltaTime;
            FlyBirdStep(ref flapTimer);
            if (CheckOutroEnd(targetX) || total >= outroMaxDuration) { done = true; break; }
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)) { skipped = true; break; }
            yield return null;
        }

        // Beat 3: jeda tenang menikmati jendela
        if (!skipped && outroEndBeat > 0f)
            yield return new WaitForSecondsRealtime(outroEndBeat);

        bird.transform.position = new Vector3(bird.transform.position.x + 5f, bird.transform.position.y, 0f);
        mainCamera.transform.position = camTarget;
        mainCamera.orthographicSize = orthoTarget;

        Debug.Log($"[Outro] selesai: skipped={skipped} | durasi={total:F2}s");
        _activeRoutine = null;
        onComplete?.Invoke();
    }

    // Selesai jika bird lewat border ATAU sudah lepas dari kanan frame kamera (window exit sejati)
    private bool CheckOutroEnd(float targetX)
    {
        if (targetX < float.MaxValue && bird.transform.position.x >= targetX) return true;
        Vector3 vp = mainCamera.WorldToViewportPoint(bird.transform.position);
        return vp.x > 1.15f;
    }

    private void FlyBirdStep(ref float flapTimer)
    {
        float dt = Time.unscaledDeltaTime;
        Vector3 pos = bird.transform.position;
        pos.x += outroFlySpeed * dt;
        pos.y = Mathf.MoveTowards(pos.y, outroTargetY, outroClimbRate * dt);
        bird.transform.position = pos;

        flapTimer += dt;
        if (flapTimer >= flapInterval)
        {
            flapTimer = 0f;
            bird.Flap();
        }
    }

    private void FlyBirdStep(ref float flapTimer, float targetX)
    {
        float dt = Time.unscaledDeltaTime;
        Vector3 pos = bird.transform.position;
        pos.x += outroFlySpeed * dt;
        pos.y = Mathf.MoveTowards(pos.y, outroTargetY, outroClimbRate * dt);
        bird.transform.position = pos;

        flapTimer += dt;
        if (flapTimer >= flapInterval)
        {
            flapTimer = 0f;
            bird.Flap();
        }
    }

    private float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);
}