using UnityEngine;

public class CameraOrbitDrag : MonoBehaviour
{
    public enum DragMode { Rotate, Move }

    [Header("References")]
    [SerializeField] private Transform target;
    [SerializeField] private PlayerInput playerInput;

    [Header("Orbit")]
    [SerializeField] private float distance = 8f;
    [SerializeField] private float sensitivity = 0.2f;
    [SerializeField] private float pitchMin = 10f;
    [SerializeField] private float pitchMax = 80f;

    [Header("Pan")]
    [SerializeField] private float panSensitivity = 0.02f;

    [Header("Smoothing")]
    [SerializeField] private float smoothSpeed = 12f;

    private float _yaw;
    private float _pitch = 45f;
    private float _yawSmoothed;
    private float _pitchSmoothed;
    private bool _locked;
    private DragMode _dragMode = DragMode.Rotate;
    private Vector3 _panOffset = Vector3.zero;

    // ── Public API ────────────────────────────────────────────────────────────

    public DragMode CurrentMode => _dragMode;
    public void ToggleDragMode() =>
        _dragMode = (_dragMode == DragMode.Rotate) ? DragMode.Move : DragMode.Rotate;
    public void SetDragMode(DragMode mode) => _dragMode = mode;
    public void SetLocked(bool locked) => _locked = locked;

    // ── Unity lifecycle ───────────────────────────────────────────────────────

    void OnEnable()
    {
        _yawSmoothed = _yaw;
        _pitchSmoothed = _pitch;
    }

    void LateUpdate()
    {
        if (target == null || playerInput == null) return;

        // CamB is only visible during RewardScreen — bail out during normal gameplay
        if (GameManager.Instance != null && GameManager.Instance.IsPlaying) return;

        float dt = Time.unscaledDeltaTime;

        if (!_locked && playerInput.IsDragging())
        {
            Vector2 drag = playerInput.GetCameraDragDelta();

            if (_dragMode == DragMode.Rotate)
            {
                _yaw += drag.x * sensitivity;
                _pitch -= drag.y * sensitivity;
                _pitch = Mathf.Clamp(_pitch, pitchMin, pitchMax);
            }
            else
            {
                Quaternion currentRot = Quaternion.Euler(_pitchSmoothed, _yawSmoothed, 0f);
                Vector3 right = currentRot * Vector3.right;
                Vector3 up = currentRot * Vector3.up;
                _panOffset -= right * (drag.x * panSensitivity);
                _panOffset -= up * (drag.y * panSensitivity);
            }
        }

        _yawSmoothed = Mathf.LerpAngle(_yawSmoothed, _yaw, dt * smoothSpeed);
        _pitchSmoothed = Mathf.Lerp(_pitchSmoothed, _pitch, dt * smoothSpeed);

        Quaternion rotation = Quaternion.Euler(_pitchSmoothed, _yawSmoothed, 0f);
        Vector3 offset = rotation * new Vector3(0f, 0f, -distance);
        transform.position = target.position + _panOffset + offset;
        transform.LookAt(target.position + _panOffset);
    }
}