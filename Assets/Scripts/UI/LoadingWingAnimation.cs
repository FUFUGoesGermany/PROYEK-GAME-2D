using UnityEngine;

public class LoadingWingAnimation : MonoBehaviour
{
    [Header("Referensi (CenterCircle harus di atas sayap di Hierarchy)")]
    [SerializeField] private RectTransform centerCircle;
    [SerializeField] private RectTransform[] wings;

    [Header("Timing (1 loop = 3 x (hold + transisi) ~ 4 detik)")]
    [SerializeField] private float holdDuration = 0.53f;
    [SerializeField] private float transitionDuration = 0.8f;

    [Header("Gerak")]
    [SerializeField] private float flipAngle = 164f;           // derajat, positif = CCW
    [SerializeField] private float closedCircleScale = 3.35f;  // 39 px -> 131 px

    private enum Pose { Circle, Bloom, Flipped }

    private Vector2[] _bloomPos;
    private float[] _bloomRot;
    private float _time;

    private void Awake()
    {
        _bloomPos = new Vector2[wings.Length];
        _bloomRot = new float[wings.Length];
        for (int i = 0; i < wings.Length; i++)
        {
            _bloomPos[i] = wings[i].anchoredPosition;
            _bloomRot[i] = wings[i].localEulerAngles.z;
        }
    }

    private void OnEnable()
    {
        _time = 0f;
        Apply(Pose.Circle, Pose.Circle, 0f);
    }

    private void Update()
    {
        // unscaled: tetap jalan saat timeScale 0. Dibatasi: tidak loncat saat loading nge-hitch.
        _time += Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        float step = holdDuration + transitionDuration;
        float t = _time % (step * 3f);
        int phase = Mathf.Min((int)(t / step), 2);

        float k = Mathf.Clamp01((t - phase * step - holdDuration) / transitionDuration);
        k = 1f - Mathf.Pow(1f - k, 3f); // ease-out cubic

        Apply((Pose)phase, (Pose)((phase + 1) % 3), k);
    }

    private void Apply(Pose from, Pose to, float k)
    {
        for (int i = 0; i < wings.Length; i++)
        {
            GetWing(from, i, out Vector2 posA, out float rotA);
            GetWing(to, i, out Vector2 posB, out float rotB);

            // Posisi lurus (bukan melingkar): ini yang bikin sayap "menjepit" lewat tengah.
            wings[i].anchoredPosition = Vector2.Lerp(posA, posB, k);
            // Lerp angka biasa (bukan Quaternion) supaya arah putarnya tidak ketukar.
            wings[i].localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(rotA, rotB, k));
        }

        float scaleA = from == Pose.Circle ? closedCircleScale : 1f;
        float scaleB = to == Pose.Circle ? closedCircleScale : 1f;
        centerCircle.localScale = Vector3.one * Mathf.Lerp(scaleA, scaleB, k);
    }

    private void GetWing(Pose pose, int i, out Vector2 pos, out float rot)
    {
        switch (pose)
        {
            case Pose.Bloom:
                pos = _bloomPos[i];
                rot = _bloomRot[i];
                break;
            case Pose.Flipped:
                pos = Quaternion.Euler(0f, 0f, flipAngle) * _bloomPos[i];
                rot = _bloomRot[i] + flipAngle;
                break;
            default: // Circle: sayap ngumpul di tengah, ketutup lingkaran
                pos = Vector2.zero;
                rot = _bloomRot[i];
                break;
        }
    }
}