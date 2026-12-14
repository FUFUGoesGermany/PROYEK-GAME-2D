using UnityEngine;

public class GameplayBGMController : MonoBehaviour
{
    [Header("BGM per Level (index = SelectedLevelIndex)")]
    [SerializeField] private AudioClip[] levelBGMs;   // 0 = BGM_Dirumah_Level1
    [SerializeField] private float fade = 0.6f;

    private GameManager _gm;
    private bool _bgmStarted;
    private bool _ended;

    private void Awake()
    {
        _gm = FindFirstObjectByType<GameManager>();
    }

    private void Update()
    {
        if (_gm == null) return;
        var st = _gm.CurrentState;

        // BGM mulai saat Countdown (3-2-1), bukan saat Playing
        if (!_bgmStarted && st == GameManager.GameState.Countdown)
        {
            _bgmStarted = true;
            int idx = GameFlowManager.Instance != null ? GameFlowManager.Instance.SelectedLevelIndex : 0;
            idx = Mathf.Clamp(idx, 0, levelBGMs.Length - 1);
            AudioManager.Ensure().PlayBGM(levelBGMs[idx], fade);
        }

        // Mati & win/lose SFX tetap milik GameplaySFXDirector (satu suara satu pemilik)
        if (!_ended && (st == GameManager.GameState.Dead || st == GameManager.GameState.LevelComplete))
        {
            _ended = true;
            AudioManager.Ensure().StopBGM(fade);
        }
    }
}