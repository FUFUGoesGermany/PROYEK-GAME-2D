using System.Collections;
using UnityEngine;

public class GameplaySFXDirector : MonoBehaviour
{
    [Header("Condition")]
    [SerializeField] private AudioClip winClip;         // SFX_Condition_WINGame
    [SerializeField] private AudioClip loseClip;        // SFX_Condition_LOSEGame
    [SerializeField] private AudioClip[] starJingles;   // [0]=1 bintang, [1]=2, [2]=3

    [Header("Abilities")]
    [SerializeField] private AudioClip boostClip;       // SFX_Abbility_Whosh
    [SerializeField] private AudioClip shieldStartClip; // kosong dulu (mintakan ke Nanda)
    [SerializeField] private AudioClip shieldEndClip;   // SFX_Abbility_Hilang

    [Header("World")]
    [SerializeField] private AudioClip hitWallClip;     // SFX_Fufu_TerkenaDinding
    [SerializeField] private AudioClip kitchenCrashClip;// SFX_BendaJatuhDapur
    [Range(0f, 1f)] [SerializeField] private float crashVolume = 0.8f;

    [Header("Pickup (opsional, isi nanti)")]
    [SerializeField] private AudioClip starPickupClip;
    [SerializeField] private AudioClip foodPickupClip;

    [Header("Timing")]
    [SerializeField] private float starJingleDelay = 0.6f;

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
        }

        Collectible.OnPicked += HandlePickup;
        FallingObject.OnCrashed += PlayCrash;
    }

    private void OnDisable()
    {
        if (_bird != null)
        {
            _bird.OnDamaged -= PlayHitWall;
            _bird.OnShieldEnded -= PlayShieldEnd;
        }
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
            AudioManager.Ensure().PlaySFX(loseClip);
        }

        // safety reset kalau retry tanpa reload scene
        if (st == GameManager.GameState.Calibration || st == GameManager.GameState.Countdown)
        {
            _winPlayed = false;
            _losePlayed = false;
        }
    }

    private IEnumerator WinSequence(int stars)
    {
        AudioManager.Ensure().PlaySFX(winClip);

        if (stars > 0 && starJingles != null && starJingles.Length > 0)
        {
            yield return new WaitForSecondsRealtime(starJingleDelay);
            int idx = Mathf.Clamp(stars, 1, starJingles.Length) - 1;
            AudioManager.Ensure().PlaySFX(starJingles[idx]);
        }
    }

    private void HandlePickup(CollectibleType type)
    {
        var am = AudioManager.Ensure();
        switch (type)
        {
            case CollectibleType.SkillBoost:  am.PlaySFX(boostClip); break;
            case CollectibleType.SkillShield: am.PlaySFX(shieldStartClip); break;
            case CollectibleType.Star:        am.PlaySFX(starPickupClip); break;
            case CollectibleType.Food:        am.PlaySFX(foodPickupClip); break;
        }
    }

    private void PlayHitWall() => AudioManager.Ensure().PlaySFX(hitWallClip);
    private void PlayShieldEnd() => AudioManager.Ensure().PlaySFX(shieldEndClip);
    private void PlayCrash() => AudioManager.Ensure().PlaySFX(kitchenCrashClip, crashVolume);
}