using UnityEngine;

public class MainMenuBGMController : MonoBehaviour
{
    [Header("BGM Main Menu")]
    [SerializeField] private AudioClip menuClip;   // BGM_MainMenu
    [SerializeField] private float fade = 0.6f;

    [Header("Sumber State Title")]
    [SerializeField] private TitleFlowController titleFlow;

    private bool _started;

    private void Awake()
    {
        if (titleFlow == null) titleFlow = FindFirstObjectByType<TitleFlowController>();
        // Title screen wajib hening — sekaligus membuang BGM sisa kalau quit dari gameplay
        AudioManager.Ensure().StopBGM(fade);
    }

    private void Update()
    {
        if (_started || titleFlow == null) return;

        // Begitu pan kamera selesai dan state jadi Menu -> BGM masuk
        if (titleFlow.State == TitleFlowController.FlowState.Menu)
        {
            _started = true;
            AudioManager.Ensure().PlayBGM(menuClip, fade);
        }
    }

    private void OnDestroy()
    {
        // Scene MainMenu dibongkar (masuk Loading / scene lain) -> BGM menu berhenti
        if (AudioManager.Instance != null) AudioManager.Instance.StopBGM(fade);
    }
}