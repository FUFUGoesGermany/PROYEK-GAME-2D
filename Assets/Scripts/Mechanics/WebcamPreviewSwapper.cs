using UnityEngine;

public class WebcamPreviewSwapper : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private RectTransform previewRoot;
    [SerializeField] private RectTransform CalibrationSlot;
    private Transform _originalParent;
    private Vector3 _originalLocalPosition;
    private Quaternion _originalLocalRotation;
    private Vector3 _originalLocalScale;
    private Vector2 _originalAnchorMin, _originalAnchorMax;
    private Vector2 _originalAnchoredPosition;
    private Vector2 _originalSizeDelta;
    private bool _inCalibration;
    private bool _init;

    private void Awake()
    {
        if (gameManager == null)
        {
            gameManager = FindObjectOfType<GameManager>();
        }

        if (previewRoot == null)
        {
            Debug.LogWarning("PreviewRoot RectTransform is not assigned.");
        }
        if (previewRoot != null && CalibrationSlot != null)
        {
            _originalParent = previewRoot.parent;
            _originalLocalPosition = previewRoot.localPosition;
            _originalLocalRotation = previewRoot.localRotation;
            _originalLocalScale = previewRoot.localScale;
            _originalAnchorMin = previewRoot.anchorMin;
            _originalAnchorMax = previewRoot.anchorMax;
            _originalAnchoredPosition = previewRoot.anchoredPosition;
            _originalSizeDelta = previewRoot.sizeDelta;
        }
    }

    private void Update()
    {
        if (gameManager == null || !_init || CalibrationSlot == null) return;

        bool cal = GameManager.GameState.Calibration == gameManager.CurrentState;
        if (cal != _inCalibration) return;
        _inCalibration = cal;

        if (cal) AttachToCalibrationSlot();
        else DetachFromCalibrationSlot();
    }

    private void AttachToCalibrationSlot()
    {
        if (previewRoot == null || CalibrationSlot == null) return;

        previewRoot.SetParent(CalibrationSlot, false);
        previewRoot.localPosition = Vector3.zero;
        previewRoot.localRotation = Quaternion.identity;
        previewRoot.localScale = Vector3.one;
        previewRoot.anchorMin = new Vector2(0f, 0f);
        previewRoot.anchorMax = new Vector2(1f, 1f);
        previewRoot.anchoredPosition = Vector2.zero;
        previewRoot.sizeDelta = Vector2.zero;
    }

    private void DetachFromCalibrationSlot()
    {
        if (previewRoot == null || _originalParent == null) return;

        previewRoot.SetParent(_originalParent, false);
        previewRoot.localPosition = _originalLocalPosition;
        previewRoot.localRotation = _originalLocalRotation;
        previewRoot.localScale = _originalLocalScale;
        previewRoot.anchorMin = _originalAnchorMin;
        previewRoot.anchorMax = _originalAnchorMax;
        previewRoot.anchoredPosition = _originalAnchoredPosition;
        previewRoot.sizeDelta = _originalSizeDelta;
    }
}
