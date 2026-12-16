using System;
using System.Collections;
using UnityEngine;

public class CutsceneController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BirdController bird;
    [SerializeField] private Camera mainCamera;

    [Header("Border Transforms (set manual di scene)")]
    [Tooltip("Titik MULAI Fufu saat intro (kamu set di kiri-bawah spawn)")]
    [SerializeField] private Transform introBorder;
    [Tooltip("Batas X selesai outro (kanan finish line)")]
    [SerializeField] private Transform outroBorder;
    [Tooltip("OPSIONAL target akhir intro (kosongkan = posisi spawn bird)")]
    [SerializeField] private Transform introEndTarget;

    [Header("Intro: arise diagonal")]
    [SerializeField] private float introStartYOffset = -9f;   // dipakai hanya jika introBorder kosong
    [SerializeField] private float introDuration = 2.4f;
    [Tooltip("Pelan -> cepat -> stop")]
    [SerializeField] private AnimationCurve introRiseCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private float introCloseUpSize = 2.5f;
    [SerializeField] private float introNormalSize = 5.4f;
    [Tooltip("Durasi kamera pulang mulus ke framing rumah setelah Fufu sampai")]
    [SerializeField] private float introSettleDuration = 0.4f;

    [Header("Outro")]
    [SerializeField] private float outroCloseUpSize = 2.5f;
    [SerializeField] private float outroDuration = 2.0f;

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

    // ============ INTRO v3: close-up follow diagonal, lalu kamera pulang ============
    private IEnumerator IntroRoutine(Action onComplete)
    {
        if (bird == null || mainCamera == null) { onComplete?.Invoke(); yield break; }

        var camFollow = mainCamera.GetComponent<CameraFollow>();
        var confiner = mainCamera.GetComponent<CameraConfiner>();
        if (camFollow != null) camFollow.SetFrozen(true);
        if (confiner != null) confiner.SetXLocked(false);   // kamera bebas mengikuti Fufu ke kanan

        // Titik akhir = spawn bird (atau target manual); titik mulai = IntroBorder-mu
        Vector3 endPos = (introEndTarget != null) ? introEndTarget.position : bird.transform.position;
        Vector3 startPos = (introBorder != null)
            ? introBorder.position
            : new Vector3(endPos.x, endPos.y + introStartYOffset, endPos.z);

        bird.SetBirdKinematic(true);
        bird.transform.position = startPos;

        float camZ = mainCamera.transform.position.z;
        Vector3 camHome = mainCamera.transform.position;    // framing rumah untuk kembali nanti

        // Kamera mulai: close-up nempel Fufu di kiri-bawah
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

            // Fufu naik diagonal ke kanan: kiri-bawah -> spawn
            bird.transform.position = Vector3.Lerp(startPos, endPos, eased);

            // Kamera mengikuti X+Y Fufu (Confiner menahan di dalam BG)
            mainCamera.transform.position = new Vector3(bird.transform.position.x, bird.transform.position.y, camZ);
            mainCamera.orthographicSize = Mathf.Lerp(introCloseUpSize, introNormalSize, eased);

            flapTimer += Time.unscaledDeltaTime;
            if (flapTimer >= flapInterval)
            {
                flapTimer = 0f;
                bird.TriggerFlapVisual();
            }

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)) { skipped = true; break; }
            yield return null;
        }

        // Fufu pasti di posisi akhir
        bird.transform.position = endPos;

        // Kamera pulang mulus ke framing rumah (X home, Y bird) sambil zoom settle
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

        if (confiner != null) confiner.SetXLocked(true);    // kunci X aktif lagi selamanya
        if (camFollow != null) camFollow.SetFrozen(false);

        _activeRoutine = null;
        onComplete?.Invoke();
    }

    // ============ OUTRO (tidak berubah) ============
    private IEnumerator OutroRoutine(Action onComplete)
    {
        if (bird == null || mainCamera == null) { onComplete?.Invoke(); yield break; }

        var camFollow = mainCamera.GetComponent<CameraFollow>();
        if (camFollow != null) camFollow.SetFrozen(true);

        float startOrtho = mainCamera.orthographicSize;
        float tZoom = 0f;
        while (tZoom < 0.3f)
        {
            tZoom += Time.unscaledDeltaTime;
            mainCamera.orthographicSize = Mathf.Lerp(startOrtho, outroCloseUpSize, tZoom / 0.3f);
            yield return null;
        }
        mainCamera.orthographicSize = outroCloseUpSize;

        bird.SetBirdKinematic(false);
        bird.SetGhostForOutro(true);

        float t = 0f;
        float flapTimer = 0f;
        float targetX = (outroBorder != null) ? outroBorder.position.x : (mainCamera.transform.position.x + 20f);

        while (bird.transform.position.x < targetX)
        {
            t += Time.unscaledDeltaTime;

            float k = Mathf.Clamp01(t / outroDuration);
            mainCamera.orthographicSize = Mathf.Lerp(outroCloseUpSize, introNormalSize, k);

            flapTimer += Time.unscaledDeltaTime;
            if (flapTimer >= flapInterval)
            {
                flapTimer = 0f;
                bird.Flap();
            }

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0))
            {
                bird.transform.position = new Vector3(targetX + 5f, bird.transform.position.y, 0f);
                mainCamera.orthographicSize = introNormalSize;
                break;
            }

            yield return null;
        }

        if (camFollow != null) camFollow.SetFrozen(false);
        mainCamera.orthographicSize = introNormalSize;
        _activeRoutine = null;
        onComplete?.Invoke();
    }
}