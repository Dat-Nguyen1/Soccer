// PlacementHUDController.cs
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlacementHUDController : MonoBehaviour
{
    [Header("Place Button")]
    [SerializeField] Button _placeButton;
    [SerializeField] TMP_Text _placeLabel;

    [Header("Drop Button")]
    [SerializeField] Button _dropButton;
    [SerializeField] TMP_Text _dropLabel;

    [Header("Camera Mode Button")]
    [Tooltip("Button that toggles between Rotate and Move (pan) camera drag modes.")]
    [SerializeField] Button _cameraModeButton;
    [SerializeField] TMP_Text _cameraModeLabel;
    [SerializeField] Image _cameraModeIcon;          // optional icon swap

    [Tooltip("Sprite shown when the camera is in Rotate mode (press to switch to Move).")]
    [SerializeField] Sprite _iconRotate;
    [Tooltip("Sprite shown when the camera is in Move mode (press to switch to Rotate).")]
    [SerializeField] Sprite _iconMove;

    [Header("Camera Orbit Reference")]
    [SerializeField] CameraOrbitDrag _cameraOrbit;

    [Header("Colors")]
    [SerializeField] Color _colorReady = Color.yellow;
    [SerializeField] Color _colorNotReady = new Color(0.55f, 0.55f, 0.55f, 1f);

    [Header("Camera Mode Button Colors")]
    [SerializeField] Color _colorRotateMode = new Color(0.20f, 0.60f, 1.00f, 1f);   // blue
    [SerializeField] Color _colorMoveMode = new Color(0.20f, 0.85f, 0.50f, 1f);   // green

    // ── Unity lifecycle ───────────────────────────────────────────────────────

    void Awake()
    {
        _placeButton?.onClick.AddListener(OnPlacePressed);
        _dropButton?.onClick.AddListener(OnDropPressed);
        _cameraModeButton?.onClick.AddListener(OnCameraModePressed);

        if (_placeLabel) _placeLabel.text = "Place";
        if (_dropLabel) _dropLabel.text = "Drop";

        // Auto-find CameraOrbitDrag if not assigned
        if (_cameraOrbit == null)
            _cameraOrbit = FindObjectOfType<CameraOrbitDrag>();

        RefreshCameraModeButton();
    }

    void Start() => SetIdle();

    // ── States ────────────────────────────────────────────────────────────────

    public void SetIdle()
    {
        SetButtonVisible(_placeButton, false);
        SetButtonVisible(_dropButton, false);
        // Keep camera mode button visible at all times so player can always switch
    }
    public void SetHoldingUpgrade()
    {
        SetButtonVisible(_placeButton, true);
        SetButtonVisible(_dropButton, true);
        _placeButton.interactable = true;
        SetPlaceColor(_colorReady);
        if (_placeLabel) _placeLabel.text = "Upgrade";
    }
    public void SetHoldingNoSnap()
    {
        SetButtonVisible(_placeButton, true);
        SetButtonVisible(_dropButton, true);
        _placeButton.interactable = false;
        SetPlaceColor(_colorNotReady);
        if (_placeLabel) _placeLabel.text = "Place";
    }


    public void SetHoldingSnapped()
    {
        SetButtonVisible(_placeButton, true);
        SetButtonVisible(_dropButton, true);
        _placeButton.interactable = true;
        SetPlaceColor(_colorReady);
        if (_placeLabel) _placeLabel.text = "Place";
    }

    // ── Button handlers ───────────────────────────────────────────────────────

    void OnPlacePressed() => BuildingPlacementController.Instance?.Place();
    void OnDropPressed() => BuildingPlacementController.Instance?.Drop();

    void OnCameraModePressed()
    {
        if (_cameraOrbit == null)
        {
            Debug.LogWarning("[PlacementHUDController] CameraOrbitDrag reference is missing.");
            return;
        }

        _cameraOrbit.ToggleDragMode();
        RefreshCameraModeButton();

        Debug.Log($"[PlacementHUDController] Camera mode → {_cameraOrbit.CurrentMode}");
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>Updates the button label, icon and tint to reflect the current drag mode.</summary>
    void RefreshCameraModeButton()
    {
        if (_cameraModeButton == null) return;

        bool isRotate = (_cameraOrbit == null) ||
                        (_cameraOrbit.CurrentMode == CameraOrbitDrag.DragMode.Rotate);

        // Label: show the CURRENT mode so the player knows what drag does right now
        if (_cameraModeLabel)
            _cameraModeLabel.text = isRotate ? " Rotate" : " Move";

        // Tint the button body
        var img = _cameraModeButton.GetComponent<Image>();
        if (img) img.color = isRotate ? _colorRotateMode : _colorMoveMode;

        // Swap optional icon sprite
        if (_cameraModeIcon != null)
            _cameraModeIcon.sprite = isRotate ? _iconRotate : _iconMove;
    }

    static void SetButtonVisible(Button btn, bool visible)
    {
        if (btn != null) btn.gameObject.SetActive(visible);
    }

    void SetPlaceColor(Color c)
    {
        if (_placeButton == null) return;
        var img = _placeButton.GetComponent<Image>();
        if (img) img.color = c;
        if (_placeLabel)
            _placeLabel.color = (c == _colorReady)
                ? Color.white
                : new Color(0.8f, 0.8f, 0.8f);
    }
}