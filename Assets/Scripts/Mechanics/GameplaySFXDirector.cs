using System.Collections;
using UnityEngine;

public class GameplaySFXDirector : MonoBehaviour
{
    [Header("Condition")]
    [SerializeField] private AudioClip winClip;
    [SerializeField] private AudioClip loseClip;
    [SerializeField] private AudioClip[] starJingles;

    [Header("Abilities")]
    [SerializeField] private AudioClip boostClip;
    [SerializeField] private AudioClip shieldStartClip;
    [SerializeField] private AudioClip shieldEndClip;

    [Header("World")]
    [SerializeField] private AudioClip kitchenCrashClip;
    [Range(0f, 1f)] [SerializeField] private float crashVolume = 0.8f;

    [Header("Pickup")]
    [SerializeField] private AudioClip starPickupClip;
    [SerializeField] private AudioClip foodPickupClip;

    [Header("Timing")]
    [SerializeField] private float starJingleDelay = 0.6f;

    [Header("Fufu")]
    [SerializeField] private AudioClip[] flapClips;
    [SerializeField] private float flapMinInterval = 0.2f;
    [SerializeField] private float flapVolume = 0.9f;
    [Range(0f, 0.15f)] [SerializeField] private float flapPitchRange = 0.05f;
    [SerializeField] private AudioClip enemyClip;
    [SerializeField] private AudioClip[] diveClips;
    [SerializeField] private AudioClip[] hitClips;
    [SerializeField] private AudioClip[] introduceClips;
    [SerializeField] private AudioClip headBumpClip;

    [Header("Suara Idle/Ceria Fufu")]
    [SerializeField] private AudioClip[] voiceClips;
    [SerializeField] private float voiceCutsceneMin = 2f;
    [SerializeField] private float voiceCutsceneMax = 4f;
    [SerializeField] private float voicePlayMin = 8f;
    [SerializeField] private float voicePlayMax = 15f;
    [SerializeField] private float voiceVolume = 0.8f;

    [Header("Anti-Spam Idle")]
    [Tooltip("Idle hanya main kalau TIDAK ada SFX lain dalam X detik terakhir")]
    [SerializeField] private float idleQuietThreshold = 1.5f;

    private int _lastDiveIndex = -1;
    private int _lastHitIndex = -1;
    private int _lastIntroduceIndex = -1;
    private bool _introPlayed;
    private float _lastFlapSfx = -999f;
    private int _lastFlapIndex = -1;
    private float _voiceTimer;
    private float _voiceTarget = 1f;
    private int _lastVoiceIndex = -1;
    private float _lastAnySfxTime = -999f;

    private GameManager _gm;
    private BirdController _bird;
    private bool _winPlayed;
    private bool _losePlayed;

    private void OnEnable()
    {
        _gm = FindFirstObjectByType<GameManager>();
        _bird = FindFirstObjectByType<BirdController>();

        if (_bird != null)
        {
            _bird.OnDamaged += PlayHitWall;
            _bird.OnShieldEnded += PlayShieldEnd;
            _bird.OnFlap += PlayFlap;
            _bird.OnDiveStart += PlayDive;
            _bird.OnHeadBump += PlayHeadBump;
        }
        EnemySpawnTrigger.OnSpawned += PlayEnemy;
        Collectible.OnPicked += HandlePickup;
        FallingObject.OnCrashed += PlayCrash;
    }

    private void OnDisable()
    {
        if (_bird != null)
        {
            _bird.OnDamaged -= PlayHitWall;
            _bird.OnShieldEnded -= PlayShieldEnd;
            _bird.OnFlap -= PlayFlap;
            _bird.OnDiveStart -= PlayDive;
            _bird.OnHeadBump -= PlayHeadBump;
        }
        EnemySpawnTrigger.OnSpawned -= PlayEnemy;
        Collectible.OnPicked -= HandlePickup;
        FallingObject.OnCrashed -= PlayCrash;
    }

    private void Update()
    {
        if (_gm == null) return;
        var st = _gm.CurrentState;

        if (!_winPlayed && st == GameManager.GameState.LevelComplete)
        {
            _winPlayed = true;
            int stars = CollectibleManager.Instance != null ? CollectibleManager.Instance.StarCount : 0;
            StartCoroutine(WinSequence(stars));
        }

        if (!_losePlayed && st == GameManager.GameState.Dead)
        {
            _losePlayed = true;
            PlaySingle(loseClip, 1f);
        }

        if (st == GameManager.GameState.Calibration || st == GameManager.GameState.Countdown)
        {
            _winPlayed = false;
            _losePlayed = false;
        }

        if (!_introPlayed && st == GameManager.GameState.CutsceneIntro)
        {
            _introPlayed = true;
            PlayIntroduce();
        }
        if (st == GameManager.GameState.Calibration) _introPlayed = false;

        UpdateVoice();
    }

    private IEnumerator WinSequence(int stars)
    {
        PlaySingle(winClip, 1f);

        if (stars > 0 && starJingles != null && starJingles.Length > 0)
        {
            yield return new WaitForSecondsRealtime(starJingleDelay);
            int idx = Mathf.Clamp(stars, 1, starJingles.Length) - 1;
            PlaySingle(starJingles[idx], 1f);
        }
    }

    private void HandlePickup(CollectibleType type)
    {
        switch (type)
        {
            case CollectibleType.SkillBoost: PlaySingle(boostClip, 1f); break;
            case CollectibleType.SkillShield: PlaySingle(shieldStartClip, 1f); break;
            case CollectibleType.Star: PlaySingle(starPickupClip, 1f); break;
            case CollectibleType.Food: PlaySingle(foodPickupClip, 1f); break;
        }
    }

    private void PlayFlap()
    {
        if (IsCutscene()) return;
        if (Time.unscaledTime - _lastFlapSfx < flapMinInterval) return;
        _lastFlapSfx = Time.unscaledTime;
        PlayRandom(flapClips, ref _lastFlapIndex, flapVolume, flapPitchRange);
    }

    private void PlayRandom(AudioClip[] clips, ref int lastIndex, float volume, float pitchRange = 0f)
    {
        if (clips == null || clips.Length == 0) return;
        int idx;
        if (clips.Length == 1) idx = 0;
        else
        {
            do { idx = Random.Range(0, clips.Length); }
            while (idx == lastIndex);
        }
        lastIndex = idx;

        float pitch = pitchRange > 0f ? 1f + Random.Range(-pitchRange, pitchRange) : 1f;
        AudioManager.Ensure().PlaySFX(clips[idx], volume, pitch);
        _lastAnySfxTime = Time.unscaledTime;
    }

    private void PlaySingle(AudioClip clip, float volume)
    {
        if (clip == null) return;
        AudioManager.Ensure().PlaySFX(clip, volume);
        _lastAnySfxTime = Time.unscaledTime;
    }

    private bool IsCutscene()
    {
        if (_gm == null) return false;
        var st = _gm.CurrentState;
        return st == GameManager.GameState.CutsceneIntro || st == GameManager.GameState.CutsceneOutro;
    }

    private void UpdateVoice()
    {
        if (voiceClips == null || voiceClips.Length == 0 || _gm == null) return;

        // GATE: jangan main kalau baru saja ada SFX lain
        if (Time.unscaledTime - _lastAnySfxTime < idleQuietThreshold) return;

        bool inCutscene = IsCutscene();
        bool inPlay = _gm.CurrentState == GameManager.GameState.Playing;
        if (!inCutscene && !inPlay)
        {
            _voiceTimer = 0f;
            return;
        }

        _voiceTimer += Time.unscaledDeltaTime;
        if (_voiceTimer < _voiceTarget) return;

        _voiceTimer = 0f;
        _voiceTarget = inCutscene
            ? Random.Range(voiceCutsceneMin, voiceCutsceneMax)
            : Random.Range(voicePlayMin, voicePlayMax);

        PlayVoice();
    }

    private void PlayVoice()
    {
        int idx;
        if (voiceClips.Length == 1) idx = 0;
        else
        {
            do { idx = Random.Range(0, voiceClips.Length); }
            while (idx == _lastVoiceIndex);
        }
        _lastVoiceIndex = idx;
        PlaySingle(voiceClips[idx], voiceVolume);
    }

    private void PlayEnemy() => PlaySingle(enemyClip, 0.7f);
    private void PlayShieldEnd() => PlaySingle(shieldEndClip, 1f);
    private void PlayCrash() => PlaySingle(kitchenCrashClip, crashVolume);
    private void PlayDive() => PlayRandom(diveClips, ref _lastDiveIndex, 0.85f);
    private void PlayHitWall() => PlayRandom(hitClips, ref _lastHitIndex, 0.9f);
    private void PlayIntroduce() => PlayRandom(introduceClips, ref _lastIntroduceIndex, 1f);
    private void PlayHeadBump() => PlaySingle(headBumpClip, 0.8f);
}