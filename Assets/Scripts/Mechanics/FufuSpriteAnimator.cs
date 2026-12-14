using UnityEngine;

public class FufuSpriteAnimator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SpriteRenderer sr;
    [SerializeField] private BirdController bird;

    [Header("Frames (slice sheet, urut sesuai mata)")]
    [SerializeField] private Sprite[] idleFrames;   // default: [frame7, frame8]
    [SerializeField] private Sprite[] flapFrames;   // default: frame1..8
    [SerializeField] private Sprite diveFrame;      // default: frame4

    [Header("Speed")]
    [SerializeField] private float idleFps = 4f;
    [SerializeField] private float flapFps = 14f;
    [SerializeField] private bool idlePingPong = true;

    [Header("Pose")]
    [SerializeField] private float diveRotation = -15f;
    [SerializeField] private float baseRotation = 0f;

    [Header("Skin System Integration")]
    [SerializeField] private bool applySkinOnStart = true;

    private enum Pose { Idle, Flap, Dive }
    private Pose _pose = Pose.Idle;
    private float _timer;
    private int _index;
    private int _pingDir = 1;
    private float _lastFlapTime = -999f;

    private void OnEnable()
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (bird == null) bird = FindFirstObjectByType<BirdController>();
        if (bird != null)
        {
            bird.OnFlap -= TriggerFlap;
            bird.OnFlap += TriggerFlap;
        }
    }

    private void OnDisable()
    {
        if (bird != null) bird.OnFlap -= TriggerFlap;
    }

    private void TriggerFlap()
    {
        _lastFlapTime = Time.time;
        if (_pose != Pose.Flap)
        {
            _pose = Pose.Flap;
            _index = 0;
            _timer = 0f;
        }
    }

    private void Start()
    {
        // Pastikan sr sudah ter-assign (kalau OnEnable belum sempat, fallback manual)
        if (sr == null) sr = GetComponent<SpriteRenderer>();

        if (applySkinOnStart && SkinManager.Instance != null)
        {
            SkinData skin = SkinManager.Instance.GetEquippedSkin();
            if (skin != null)
            {
                // Timpa array frame kalau skin punya sprite khusus
                if (skin.idleFrames != null && skin.idleFrames.Length > 0) idleFrames = skin.idleFrames;
                if (skin.flapFrames != null && skin.flapFrames.Length > 0) flapFrames = skin.flapFrames;
                if (skin.diveFrame != null) diveFrame = skin.diveFrame;
                
                // Terapkan Tint (warna fallback kalau sprite kosong)
                if (sr != null) sr.color = skin.tintColor;

                Debug.Log($"[FufuAnimator] Skin diterapkan: {skin.skinName} (tint={skin.tintColor})");
            }
            else
            {
                Debug.LogWarning("[FufuAnimator] SkinManager.Instance tidak punya skin equipped.");
            }
        }
    }

    private void Update()
    {
        bool diving = bird != null && bird.IsDiving;

        if (diving)
        {
            _pose = Pose.Dive;
        }
        else if (_pose == Pose.Dive)
        {
            _pose = Pose.Idle;
            _index = 0;
            _timer = 0f;
        }

        switch (_pose)
        {
            case Pose.Dive:
                SetSprite(diveFrame);
                SetRot(diveRotation);
                break;

            case Pose.Flap:
                AdvanceFlap();
                SetRot(baseRotation);
                break;

            default:
                Advance(idleFrames, idleFps, idlePingPong);
                SetRot(baseRotation);
                break;
        }
    }

    private void AdvanceFlap()
    {
        if (flapFrames == null || flapFrames.Length == 0) { _pose = Pose.Idle; return; }

        _timer += Time.deltaTime;
        float interval = 1f / Mathf.Max(1f, flapFps);
        while (_timer >= interval)
        {
            _timer -= interval;
            _index++;
            if (_index >= flapFrames.Length)
            {
                // siklus selesai: kalau masih kepak beruntun -> loop; kalau tidak -> hover
                if (Time.time - _lastFlapTime <= 0.4f) _index = 0;
                else { _index = 0; _pose = Pose.Idle; return; }
            }
        }
        SetSprite(flapFrames[_index]);
    }

    private void Advance(Sprite[] frames, float fps, bool pingPong)
    {
        if (frames == null || frames.Length == 0) return;

        _timer += Time.deltaTime;
        float interval = 1f / Mathf.Max(1f, fps);
        while (_timer >= interval)
        {
            _timer -= interval;
            if (pingPong && frames.Length > 1)
            {
                _index += _pingDir;
                if (_index >= frames.Length) { _index = frames.Length - 2; _pingDir = -1; }
                if (_index < 0) { _index = 1; _pingDir = 1; }
            }
            else
            {
                _index = (_index + 1) % frames.Length;
            }
        }
        SetSprite(frames[_index]);
    }

    private void SetSprite(Sprite s)
    {
        if (s != null && sr.sprite != s) sr.sprite = s;
    }

    private void SetRot(float z)
    {
        var e = transform.eulerAngles;
        if (Mathf.Abs(e.z - z) > 0.01f) transform.eulerAngles = new Vector3(0f, 0f, z);
    }
}