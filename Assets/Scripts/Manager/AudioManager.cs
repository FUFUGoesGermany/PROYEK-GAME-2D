using System.Collections;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("SFX Default")]
    [Tooltip("SFX klik default untuk semua tombol (UIButtonSound tanpa clip otomatis pakai ini)")]
    [SerializeField] private AudioClip uiClickClip;
    [SerializeField] private float uiClickVolume = 0.8f;

    [Header("Volume (0-1), tersimpan di SaveSystem")]
    [Range(0f, 1f)] [SerializeField] private float masterVolume = 1f;
    [Range(0f, 1f)] [SerializeField] private float bgmVolume = 0.7f;
    [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.9f;

    [Header("Ambience")]
    [Range(0f, 1f)] [SerializeField] private float ambienceVolume = 0.5f;
    private AudioSource _amb;
    private Coroutine _ambRoutine;



    private AudioSource _bgm;
    private AudioSource _sfx;
    private bool _muted;
    private Coroutine _bgmRoutine;

    private float EffectiveMaster => _muted ? 0f : masterVolume;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        _bgm = gameObject.AddComponent<AudioSource>();
        _bgm.loop = true;
        _sfx = gameObject.AddComponent<AudioSource>();
        _amb = gameObject.AddComponent<AudioSource>();
        _amb.loop = true;
        if (SaveSystem.IsFreshSave)
        {
            SaveSystem.Data.volMaster = masterVolume;
            SaveSystem.Data.volBgm = bgmVolume;
            SaveSystem.Data.volSfx = sfxVolume;
            SaveSystem.Save();
        }

        LoadVolumes();
    }

    public static AudioManager Ensure()
    {
        if (Instance == null)
        {
            var go = new GameObject("AudioManager");
            go.AddComponent<AudioManager>();
        }
        return Instance;
    }

    // ================= BGM =================
    public void PlayBGM(AudioClip clip, float fade = 0.6f)
    {
        if (clip == null) return;
        if (_bgm.clip == clip && _bgm.isPlaying) return;
        if (_bgmRoutine != null) StopCoroutine(_bgmRoutine);   // hanya BGM, bukan ambience
        _bgmRoutine = StartCoroutine(FadeToClip(clip, fade));
    }

    public void StopBGM(float fade = 0.6f)
    {
        if (_bgmRoutine != null) StopCoroutine(_bgmRoutine);
        _bgmRoutine = StartCoroutine(FadeOut(fade));
    }

    private IEnumerator FadeToClip(AudioClip clip, float fade)
    {
        if (_bgm.isPlaying)
        {
            float from = _bgm.volume;
            float t = 0f;
            while (t < fade)
            {
                t += Time.unscaledDeltaTime;
                _bgm.volume = Mathf.Lerp(from, 0f, t / fade);
                yield return null;
            }
        }

        _bgm.clip = clip;
        _bgm.loop = true;
        _bgm.volume = 0f;
        _bgm.Play();

        float target = bgmVolume * EffectiveMaster;
        float t2 = 0f;
        while (t2 < fade)
        {
            t2 += Time.unscaledDeltaTime;
            _bgm.volume = Mathf.Lerp(0f, target, t2 / fade);
            yield return null;
        }
        _bgm.volume = target;
        _bgmRoutine = null;
    }

    private IEnumerator FadeOut(float fade)
    {
        float from = _bgm.volume;
        float t = 0f;
        while (t < fade)
        {
            t += Time.unscaledDeltaTime;
            _bgm.volume = Mathf.Lerp(from, 0f, t / fade);
            yield return null;
        }
        _bgm.Stop();
        _bgm.clip = null;
        _bgmRoutine = null;
    }

    // ================= SFX =================
    public void PlaySFX(AudioClip clip, float volumeScale = 1f, float pitch = 1f)
    {
        if (clip == null) return;
        _sfx.pitch = pitch;
        _sfx.PlayOneShot(clip, volumeScale * sfxVolume * EffectiveMaster);
        _sfx.pitch = 1f;   // one-shot sudah merekam pitch saat dipanggil
    }

    public void PlayAmbience(AudioClip clip, float fade = 1f)
    {
        if (clip == null) return;
        if (_amb.clip == clip && _amb.isPlaying) return;
        if (_ambRoutine != null) StopCoroutine(_ambRoutine);
        _ambRoutine = StartCoroutine(FadeAmbience(clip, fade));
    }

    public void StopAmbience(float fade = 0.6f)
    {
        if (_ambRoutine != null) StopCoroutine(_ambRoutine);
        _ambRoutine = StartCoroutine(FadeAmbience(null, fade));
    }

    private IEnumerator FadeAmbience(AudioClip clip, float fade)
    {
        float from = _amb.volume;
        float t = 0f;
        while (t < fade)
        {
            t += Time.unscaledDeltaTime;
            _amb.volume = Mathf.Lerp(from, 0f, t / fade);
            yield return null;
        }
        _amb.Stop();
        _amb.clip = clip;
        if (clip == null) { _ambRoutine = null; yield break; }

        _amb.volume = 0f;
        _amb.Play();
        float target = ambienceVolume * EffectiveMaster;
        t = 0f;
        while (t < fade)
        {
            t += Time.unscaledDeltaTime;
            _amb.volume = Mathf.Lerp(0f, target, t / fade);
            yield return null;
        }
        _amb.volume = target;
        _ambRoutine = null;
    }

    public void PlayUIClick() => PlaySFX(uiClickClip, uiClickVolume);

    // ================= VOLUME & MUTE =================
    public bool IsMuted => _muted;

    public void SetMuted(bool muted)
    {
        _muted = muted;
        SaveSystem.Data.audioMuted = muted;
        SaveSystem.Save();
        ApplyVolumes();
        Debug.Log($"[AudioManager] Audio {(muted ? "OFF" : "ON")}");
    }

    public void SetVolumes(float master, float bgm, float sfx)
    {
        masterVolume = master; bgmVolume = bgm; sfxVolume = sfx;
        SaveSystem.Data.volMaster = master;
        SaveSystem.Data.volBgm = bgm;
        SaveSystem.Data.volSfx = sfx;
        SaveSystem.Save();
        ApplyVolumes();
    }

    private void ApplyVolumes()
    {
        if (_bgm != null) _bgm.volume = bgmVolume * EffectiveMaster;
        if (_amb != null && _amb.isPlaying) _amb.volume = ambienceVolume * EffectiveMaster;
    }

    private void LoadVolumes()
    {
        masterVolume = SaveSystem.Data.volMaster;
        bgmVolume = SaveSystem.Data.volBgm;
        sfxVolume = SaveSystem.Data.volSfx;
        _muted = SaveSystem.Data.audioMuted;
        ApplyVolumes();
    }

    private void OnApplicationQuit() => SaveSystem.Save();
    private void OnApplicationPause(bool pause) { if (pause) SaveSystem.Save(); }
}