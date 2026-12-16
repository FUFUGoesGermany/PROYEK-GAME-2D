using UnityEngine;

public class SceneBGM : MonoBehaviour
{
    [SerializeField] private AudioClip clip;
    [SerializeField] private float fade = 0.6f;

    private void Awake()
    {
        if (clip != null) AudioManager.Ensure().PlayBGM(clip, fade);
    }
}