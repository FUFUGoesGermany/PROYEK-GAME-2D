using UnityEngine;

public class TitleAmbienceController : MonoBehaviour
{
    [Tooltip("Ambience title: angin + kicau burung jauh, loop mulus")]
    [SerializeField] private AudioClip titleAmbienceClip;
    [Tooltip("Opsional: ambience menu (dengung kota halus). Kosong = ambience title lanjut")]
    [SerializeField] private AudioClip menuAmbienceClip;
    [SerializeField] private TitleFlowController titleFlow;
    [SerializeField] private float fadeIn = 1.2f;
    [SerializeField] private float crossFade = 1.5f;

    private void Awake()
    {
        if (titleFlow == null) titleFlow = FindFirstObjectByType<TitleFlowController>();
        if (titleFlow != null) titleFlow.OnMenuArrived += HandleMenu;
        AudioManager.Ensure().PlayAmbience(titleAmbienceClip, fadeIn);
    }

    private void HandleMenu()
    {
        if (menuAmbienceClip != null)
            AudioManager.Ensure().PlayAmbience(menuAmbienceClip, crossFade);
    }

    private void OnDestroy()
    {
        if (titleFlow != null) titleFlow.OnMenuArrived -= HandleMenu;
        // Scene MainMenu unload (masuk Loading/Gameplay atau quit): ambience pamit sendiri
        if (AudioManager.Instance != null)
            AudioManager.Instance.StopAmbience(0.4f);
    }
}