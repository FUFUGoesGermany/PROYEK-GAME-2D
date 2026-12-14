using System.Collections;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Volume (0-1), tersimpan di PlayerPrefs")]
    [Range(0f, 1f)] [SerializeField] private float masterVolume = 1f;
    [Range(0f, 1f)] [SerializeField] private float bgmVolume = 0.7f;
    [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.9f;

    private AudioSource _bgm;
    private AudioSource _sfx;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        _bgm = gameObject.AddComponent<AudioSource>();
        _bgm.loop = true;
        _sfx = gameObject.AddComponent<AudioSource>();

        LoadVolumes();
    }

    // Untuk editor play-langsung & pemanggil awal: pastikan instance ada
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
        StopAllCoroutines();
        StartCoroutine(FadeToClip(clip, fade));
    }

    public void StopBGM(float fade = 0.6f)
    {
        StopAllCoroutines();
        StartCoroutine(FadeOut(fade));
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

        float target = bgmVolume * masterVolume;
        float t2 = 0f;
        while (t2 < fade)
        {
            t2 += Time.unscaledDeltaTime;
            _bgm.volume = Mathf.Lerp(0f, target, t2 / fade);
            yield return null;
        }
        _bgm.volume = target;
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
    }

    // ================= SFX =================
    public void PlaySFX(AudioClip clip, float volumeScale = 1f)
    {
        if (clip == null) return;
        _sfx.PlayOneShot(clip, volumeScale * sfxVolume * masterVolume);
    }

    // ================= Volume =================
    public void SetVolumes(float master, float bgm, float sfx)
    {
        masterVolume = master; bgmVolume = bgm; sfxVolume = sfx;
        PlayerPrefs.SetFloat("vol_master", masterVolume);
        PlayerPrefs.SetFloat("vol_bgm", bgmVolume);
        PlayerPrefs.SetFloat("vol_sfx", sfxVolume);
        PlayerPrefs.Save();
        if (_bgm != null && !IsFading()) _bgm.volume = bgmVolume * masterVolume;
    }

    private bool IsFading() => _bgm != null && _bgm.isPlaying && false; // placeholder aman

    private void LoadVolumes()
    {
        masterVolume = PlayerPrefs.GetFloat("vol_master", masterVolume);
        bgmVolume = PlayerPrefs.GetFloat("vol_bgm", bgmVolume);
        sfxVolume = PlayerPrefs.GetFloat("vol_sfx", sfxVolume);
    }
}