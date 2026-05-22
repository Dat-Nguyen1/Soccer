using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using DG.Tweening;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class BuildingPlacementController : MonoBehaviour
{
    public static BuildingPlacementController Instance { get; private set; }

    #region Inspector Fields

    [Header("References")]
    [SerializeField] Camera _cam;
    [SerializeField] PlayerInput _playerInput;
    [SerializeField] PlacementHUDController _placementHUD;

    [Header("Raycasts")]
    [SerializeField] LayerMask _groundMask = ~0;
    [SerializeField] LayerMask _pickupMask = ~0;
    [SerializeField] LayerMask _slotLayerMask = ~0;
    [SerializeField] float _groundFallbackY = 0f;
    [SerializeField] float _lookRayDistance = 40f;
    [SerializeField] float _pickupRayDistance = 8f;
    [Header("Audio")]
    [SerializeField] SoundDefinition _placeSoundDef;
    [Header("Hold")]
    [SerializeField] Vector3 _holdOffset = new Vector3(0f, 0f, 3f);
    [SerializeField] float _holdSmoothing = 12f;

    [Header("Snap Tween")]
    [SerializeField] float _snapDuration = 0.15f;
    [SerializeField] Ease _snapEase = Ease.OutBack;

    [Header("Drop Settle")]
    [SerializeField] float _dropSettleTimeout = 4f;

    [Header("Ghost Colours")]
    [SerializeField] Color _colorSnapped = new Color(0.2f, 1f, 0.3f, 0.5f);  // green  — can place
    [SerializeField] Color _colorMerge = new Color(1f, 0.9f, 0f, 0.6f);    // yellow — upgrade
    [SerializeField] Color _colorBlocked = new Color(1f, 0f, 0f, 0.6f);      // red    — blocked

    [Header("Shake")]
    [SerializeField] float _shakeDuration = 0.4f;
    [SerializeField] float _shakeStrength = 0.06f;
    [SerializeField] int _shakeVibrato = 20;

    [Header("Overlap Check")]
    [SerializeField] float _overlapShrink = 0.9f;

    #endregion

    #region Private State

    EquipmentBase _held;
    Rigidbody _heldRb;
    Vector3 _smoothedHoldPos;

    PlacementSlot _lockedSlot;
    Vector3 _snapTargetPos;
    Quaternion _snapTargetRot;

    enum SnapState { None, Tweening, Locked }
    SnapState _snapState;

    bool _isBlockedByOverlap;

    GhostMaterialSet _ghost;
    GhostMaterialSet _mergeHighlight;
    WeaponBuildingBase _previewingTurret;

    readonly Dictionary<Transform, int> _originalLayers = new();
    readonly HashSet<GameObject> _shaking = new();
    readonly Dictionary<GameObject, Coroutine> _settleCoroutines = new();
    readonly List<GameObject> _rewardBuildings = new();

    bool IsHolding => _held != null;

    #endregion

    #region Unity Lifecycle

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(this); return; }
        Instance = this;
        if (!_cam) _cam = Camera.main;
    }

    void Update()
    {
        if (IsHolding) HoldingUpdate();
        else IdleUpdate();
    }

    #endregion

    #region UI Hit-Test Helper

    static bool IsPointerOverUI()
    {
        if (EventSystem.current == null) return false;

        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            return EventSystem.current.IsPointerOverGameObject(0);

        return EventSystem.current.IsPointerOverGameObject(-1);
    }

    #endregion

    #region Idle

    void IdleUpdate()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsPlaying) return;
        if (_playerInput == null || !_playerInput.WasClickedThisFrame()) return;

        var pointerData = new PointerEventData(EventSystem.current)
        { position = Mouse.current.position.ReadValue() };
        var results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointerData, results);
        if (results.Count == 0)
            Debug.Log("[BPC] Không có UI nào chặn");
        else
            foreach (var r in results)
                Debug.Log($"[BPC] UI bị hit: {r.gameObject.name} | " +
                          $"{r.gameObject.GetComponent<Graphic>()?.GetType().Name} | " +
                          $"raycastTarget={r.gameObject.GetComponent<Graphic>()?.raycastTarget}");

        if (IsPointerOverUI()) return;

        var ray = PointerRay();
        if (!Physics.Raycast(ray, out RaycastHit hit, _pickupRayDistance, _pickupMask,
                QueryTriggerInteraction.Ignore)) return;

        var eq = hit.collider.GetComponentInParent<EquipmentBase>();
        if (eq == null) return;

        if (!eq.IsPickupable || (eq is PlatformBase && eq.HasOccupiedSlots))
        {
            StartCoroutine(ShakeBuilding(hit.collider.gameObject));
            return;
        }

        CancelSettleCoroutine(eq.gameObject);
        PickUp(eq);
    }

    #endregion

    #region Holding

    void HoldingUpdate()
    {
        if (_snapState == SnapState.Locked)
        {
            _held.transform.SetPositionAndRotation(_snapTargetPos, _snapTargetRot);

            // Only color change while locked: green if clear, red if overlapping
            bool wasBlocked = _isBlockedByOverlap;
            _isBlockedByOverlap = IsOverlappingNearbyBuildings();
            if (_isBlockedByOverlap != wasBlocked)
                _ghost.SetColor(_isBlockedByOverlap ? _colorBlocked : _colorSnapped);

            if (RaycastSlot() != _lockedSlot) ReleaseSlot();
            return;
        }

        if (_snapState == SnapState.Tweening)
        {
            if (RaycastSlot() != _lockedSlot) ReleaseSlot();
            return;
        }

        // Free hold — no color change, just move the object
        Vector3 target = HoldOffsetWorldPos();
        _smoothedHoldPos = Vector3.Lerp(_smoothedHoldPos, target, _holdSmoothing * Time.deltaTime);
        _held.transform.position = _smoothedHoldPos;

        var slot = RaycastSlot();
        if (slot != null)
        {
            if (slot != _lockedSlot) SnapToSlot(slot);
        }
        else if (_lockedSlot != null)
        {
            ReleaseSlot();
        }
    }

    Vector3 HoldOffsetWorldPos()
    {
        var ray = CenterRay();
        Vector3 basePos = ray.GetPoint(_holdOffset.z);
        basePos += _cam.transform.right * _holdOffset.x;
        basePos += _cam.transform.up * _holdOffset.y;
        return basePos;
    }

    PlacementSlot RaycastSlot()
    {
        if (_held == null) return null;
        if (!Physics.Raycast(CenterRay(), out RaycastHit hit, _lookRayDistance,
                _slotLayerMask, QueryTriggerInteraction.Collide)) return null;

        var slot = hit.collider.GetComponentInParent<PlacementSlot>();
        if (slot == null) return null;

        bool compatible = slot.IsOccupied ? CanMergeWith(slot) : _held.IsCompatibleWith(slot);
        return compatible ? slot : null;
    }

    void SnapToSlot(PlacementSlot slot)
    {
        _lockedSlot = slot;
        _snapTargetPos = slot.transform.position + slot.transform.TransformDirection(_held.snapOffset);
        _snapTargetRot = slot.transform.rotation * Quaternion.Euler(_held.snapRotationOffset);
        _isBlockedByOverlap = false;

        bool isMerge = slot.IsOccupied && CanMergeWith(slot);

        if (isMerge)
        {
            SetHeldVisible(false);
            BeginMergePreview(slot.OccupyingEquipment?.GetComponent<WeaponBuildingBase>());
            _held.transform.SetPositionAndRotation(_snapTargetPos, _snapTargetRot);
            _snapState = SnapState.Locked;
            _placementHUD?.SetHoldingUpgrade();

            // Yellow — upgrade/merge
            _ghost.SetColor(_colorMerge);
        }
        else
        {
            CancelMergePreview();
            SetHeldVisible(true);
            _snapState = SnapState.Tweening;

            _held.transform.DOKill();
            _held.transform.DOMove(_snapTargetPos, _snapDuration)
                .SetEase(_snapEase).SetUpdate(true);
            _held.transform.DORotateQuaternion(_snapTargetRot, _snapDuration)
                .SetEase(_snapEase).SetUpdate(true)
                .OnComplete(() =>
                {
                    if (_held == null || _lockedSlot != slot) return;
                    _held.transform.SetPositionAndRotation(_snapTargetPos, _snapTargetRot);
                    _snapState = SnapState.Locked;
                });

            _placementHUD?.SetHoldingSnapped();

            // Green — valid empty slot
            _ghost.SetColor(_colorSnapped);
        }
    }

    void ReleaseSlot()
    {
        if (_held != null)
        {
            _held.transform.DOKill();
            _held.transform.rotation = Quaternion.identity;
        }

        CancelMergePreview();
        SetHeldVisible(true);

        _lockedSlot = null;
        _snapState = SnapState.None;
        _snapTargetPos = Vector3.zero;
        _snapTargetRot = Quaternion.identity;
        _isBlockedByOverlap = false;

        // Restore to building's own default color (no tint)
        _ghost.RestoreColor();
        _placementHUD?.SetHoldingNoSnap();
    }

    #endregion

    #region Overlap Check

    bool IsOverlappingNearbyBuildings()
    {
        if (_held == null) return false;

        var heldColliders = _held.GetComponentsInChildren<Collider>();
        if (heldColliders.Length == 0) return false;

        var nearbyColliders = Physics.OverlapSphere(
            _snapTargetPos,
            10f,
            _pickupMask,
            QueryTriggerInteraction.Ignore
        );

        foreach (var other in nearbyColliders)
        {
            if (other.transform.IsChildOf(_held.transform) ||
                other.gameObject == _held.gameObject) continue;

            foreach (var heldCol in heldColliders)
            {
                if (heldCol.isTrigger) continue;

                bool overlapping = Physics.ComputePenetration(
                    heldCol, _snapTargetPos, _snapTargetRot,
                    other, other.transform.position, other.transform.rotation,
                    out _, out _);

                if (overlapping) return true;
            }
        }

        return false;
    }

    #endregion

    #region Merge Check

    bool CanMergeWith(PlacementSlot slot)
    {
        if (UpgradeManager.Instance == null) return false;

        var heldWeapon = _held?.GetComponent<WeaponBuildingBase>();
        var slotWeapon = slot.OccupyingEquipment?.GetComponent<WeaponBuildingBase>();

        if (heldWeapon?.turretData == null || slotWeapon?.turretData == null) return false;
        return UpgradeManager.Instance.TryGetResult(heldWeapon.turretData, slotWeapon.turretData) != null;
    }

    #endregion

    #region Public API

    public void BeginPlacement(GameObject prefab)
    {
        if (!prefab) return;
        if (!prefab.GetComponent<EquipmentBase>() && !prefab.GetComponent<SlotContainer>())
        {
            Debug.LogError($"[BPC] '{prefab.name}' không có EquipmentBase hoặc SlotContainer.");
            return;
        }

        if (IsHolding) CancelPlacement();

        var go = Instantiate(prefab, CameraLookPoint(), Quaternion.identity);
        _rewardBuildings.Add(go);
        _held = go.GetComponent<EquipmentBase>();
        EnterHolding();
    }

    public void PickUp(EquipmentBase eq)
    {
        if (eq == null || IsHolding) return;

        var buff = eq.GetComponent<BuffEquipmentBase>();
        if (buff != null && buff.IsBuffActive && buff.buffData?.energy > 0)
        {
            var stats = PlayerStatsManager.Instance;
            if (stats != null && (stats.CurrentEnergy - buff.buffData.energy) < stats.TotalEnergyUsed)
            {
                StartCoroutine(ShakeBuilding(eq.gameObject));
                UIManager.Instance?.TriggerEnergyAlarm();
                return;
            }
        }

        eq.IsPickupable = false;
        eq.OccupiedSlot?.Release();
        _held = eq;
        EnterHolding();
    }

    public void Place()
    {
        if (!IsHolding || _lockedSlot == null) return;

        if (_isBlockedByOverlap)
        {
            StartCoroutine(ShakeBuilding(_held.gameObject));
            return;
        }

        var weapon = _held.GetComponent<WeaponBuildingBase>();
        if (weapon?.weaponData != null)
        {
            var stats = PlayerStatsManager.Instance;
            if (stats != null)
            {
                int usedAfter = PlayerBuildingManager.Instance.TotalEnergyUsed() + weapon.weaponData.energyCost;
                if (usedAfter > stats.CurrentEnergy)
                {
                    UIManager.Instance?.TriggerEnergyAlarm();
                    return;
                }
            }
        }

        _held.transform.DOKill();
        _held.transform.SetPositionAndRotation(_snapTargetPos, _snapTargetRot);
        _ghost.Restore();

        if (_lockedSlot.IsOccupied)
            ExecuteMerge();
        else
            ExecutePlace();
    }

    public void Drop()
    {
        if (!IsHolding) return;

        _held.transform.DOKill();
        _ghost.Restore();

        var go = _held.gameObject;
        var eq = _held;
        var rb = _heldRb;

        RestoreLayers();
        ExitHolding();

        if (rb != null)
        {
            rb.constraints = RigidbodyConstraints.None;
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.WakeUp();
        }
        else
        {
            var newRb = go.AddComponent<Rigidbody>();
            newRb.interpolation = RigidbodyInterpolation.Interpolate;
            newRb.WakeUp();
        }

        _settleCoroutines[go] = StartCoroutine(RestorePickupAfterSettle(go, eq));
    }

    public void CancelPlacement()
    {
        if (IsHolding)
        {
            _held.transform.DOKill();
            _ghost.Restore();
            _rewardBuildings.Remove(_held.gameObject);
            Destroy(_held.gameObject);
        }
        ExitHolding();
    }

    public void DestroyUnplacedRewardBuildings()
    {
        if (IsHolding)
        {
            _held.transform.DOKill();
            _ghost.Restore();
            _rewardBuildings.Remove(_held.gameObject);
            Destroy(_held.gameObject);
            ExitHolding();
        }

        foreach (var go in _rewardBuildings)
            if (go) Destroy(go);

        _rewardBuildings.Clear();
    }

    #endregion

    #region Place / Merge Helpers

    void ExecutePlace()
    {
        if (_lockedSlot.TryOccupy(_held))
        {
            var rb = _held.GetComponent<Rigidbody>();
            if (rb != null) rb.interpolation = RigidbodyInterpolation.None;

            // ── Play placement sound ──────────────────────────────────────────
            if (_placeSoundDef != null)
                AudioSoundManager.Play(_placeSoundDef, _held.transform.position);

            _held.FreezePhysics();
            _rewardBuildings.Remove(_held.gameObject);
            RestoreLayers();
            ExitHolding();
        }
        else
        {
            Debug.LogWarning("[BPC] Slot từ chối equipment.");
            ResetToFreeHold();
        }
    }

    void ExecuteMerge()
    {
        var heldWeapon = _held.GetComponent<WeaponBuildingBase>();
        var slotWeapon = _lockedSlot.OccupyingEquipment?.GetComponent<WeaponBuildingBase>();
        var slotGO = _lockedSlot.OccupyingEquipment?.gameObject;
        var cachedSlot = _lockedSlot;

        if (heldWeapon?.turretData == null || slotWeapon?.turretData == null)
        {
            Debug.LogWarning("[BPC] Không có công thức nâng cấp cho tổ hợp này.");
            ResetToFreeHold();
            return;
        }

        _mergeHighlight.Restore();
        cachedSlot.Release();
        _rewardBuildings.Remove(_held.gameObject);
        RestoreLayers();

        var result = UpgradeManager.Instance?.TryMerge(
            heldWeapon.turretData, _held.gameObject,
            slotWeapon.turretData, slotGO,
            cachedSlot.transform.position,
            cachedSlot.transform.rotation);

        ExitHolding();

        if (result == null) return;

        var resultEq = result.GetComponent<EquipmentBase>();
        if (resultEq == null) return;
        var resultRb = result.GetComponent<Rigidbody>();           // ← ADD
        if (resultRb != null) resultRb.interpolation = RigidbodyInterpolation.None;
        resultEq.FreezePhysics();
        Vector3 pos = cachedSlot.transform.position + cachedSlot.transform.TransformDirection(resultEq.snapOffset);
        Quaternion rot = cachedSlot.transform.rotation * Quaternion.Euler(resultEq.snapRotationOffset);
        result.transform.SetPositionAndRotation(pos, rot);
        cachedSlot.TryOccupy(resultEq);
    }

    void ResetToFreeHold()
    {
        // Re-apply ghost but restore default color — no tint until next slot entry
        _ghost.Apply(_held);
        _ghost.RestoreColor();
        _lockedSlot = null;
        _snapState = SnapState.None;
        _isBlockedByOverlap = false;
    }

    #endregion

    #region Layer Save / Restore

    void SaveLayers(GameObject go)
    {
        _originalLayers.Clear();
        foreach (var t in go.GetComponentsInChildren<Transform>(true))
            _originalLayers[t] = t.gameObject.layer;
    }

    void RestoreLayers()
    {
        foreach (var kvp in _originalLayers)
            if (kvp.Key != null)
                kvp.Key.gameObject.layer = kvp.Value;
        _originalLayers.Clear();
    }

    #endregion

    #region State Transitions

    void EnterHolding()
    {
        _lockedSlot = null;
        _snapState = SnapState.None;
        _snapTargetPos = Vector3.zero;
        _snapTargetRot = Quaternion.identity;
        _isBlockedByOverlap = false;

        if (_held == null) return;

        _held.IsPickupable = false;
        _held.transform.rotation = Quaternion.identity;

        _heldRb = _held.GetComponent<Rigidbody>();
        if (_heldRb != null)
        {
            _heldRb.linearVelocity = Vector3.zero;
            _heldRb.angularVelocity = Vector3.zero;
            _heldRb.isKinematic = true;
            _heldRb.useGravity = false;
            _heldRb.constraints = RigidbodyConstraints.None;
        }

        _smoothedHoldPos = HoldOffsetWorldPos();

        SaveLayers(_held.gameObject);
        SetLayerRecursive(_held.gameObject, gameObject.layer);

        // Apply ghost using the building's own material color as the base — no tint
        _ghost = new GhostMaterialSet();
        _ghost.Apply(_held);

        SlotHighlightManager.Instance?.Activate(_held);
        _placementHUD?.SetHoldingNoSnap();
    }

    void ExitHolding()
    {
        if (_heldRb != null)
        {
            _heldRb.constraints = RigidbodyConstraints.FreezeAll;
            _heldRb.linearVelocity = Vector3.zero;
            _heldRb.angularVelocity = Vector3.zero;
        }

        CancelMergePreview();
        SetHeldVisible(true);

        _snapState = SnapState.None;
        _snapTargetPos = Vector3.zero;
        _snapTargetRot = Quaternion.identity;
        _isBlockedByOverlap = false;
        _heldRb = null;
        _held = null;
        _lockedSlot = null;

        _originalLayers.Clear();

        _ghost?.Cleanup();
        _ghost = null;

        SlotHighlightManager.Instance?.Deactivate();
        _placementHUD?.SetIdle();
    }

    #endregion

    #region Settle Coroutine

    IEnumerator RestorePickupAfterSettle(GameObject go, EquipmentBase eq)
    {
        if (go == null) yield break;

        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();

        var rb = go.GetComponent<Rigidbody>();
        float elapsed = 0f;

        while (go != null && rb != null && !rb.IsSleeping())
        {
            elapsed += Time.unscaledDeltaTime;
            if (elapsed >= _dropSettleTimeout) break;
            yield return null;
        }

        if (eq != null && go != null)
            eq.IsPickupable = true;

        _settleCoroutines.Remove(go);
    }

    void CancelSettleCoroutine(GameObject go)
    {
        if (!_settleCoroutines.TryGetValue(go, out var c)) return;
        if (c != null) StopCoroutine(c);
        _settleCoroutines.Remove(go);
    }

    #endregion

    #region Camera & Raycasts

    Ray PointerRay()
    {
        Vector2 pos = Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed
            ? Touchscreen.current.primaryTouch.position.ReadValue()
            : Mouse.current.position.ReadValue();
        return _cam.ScreenPointToRay(pos);
    }

    Ray CenterRay() => _cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

    Vector3 CameraLookPoint()
    {
        var ray = CenterRay();
        var mask = IsHolding
            ? (LayerMask)(_groundMask.value & ~(1 << _held.gameObject.layer))
            : _groundMask;

        if (Physics.Raycast(ray, out RaycastHit hit, _lookRayDistance, mask))
            return hit.point;

        var plane = new Plane(Vector3.up, Vector3.up * _groundFallbackY);
        return plane.Raycast(ray, out float d) ? ray.GetPoint(d) : ray.GetPoint(_lookRayDistance * 0.5f);
    }

    #endregion

    #region Ghost / Merge Highlight

    void BeginMergePreview(WeaponBuildingBase target)
    {
        if (target == _previewingTurret) return;
        CancelMergePreview();
        _previewingTurret = target;

        _mergeHighlight = new GhostMaterialSet();
        _mergeHighlight.Apply(target, _colorMerge);
    }

    void CancelMergePreview()
    {
        _mergeHighlight?.Restore();
        _mergeHighlight = null;
        _previewingTurret = null;
    }

    #endregion

    #region Shake

    IEnumerator ShakeBuilding(GameObject go)
    {
        if (go == null || !_shaking.Add(go)) yield break;

        go.transform.DOKill();
        Vector3 origin = go.transform.position;
        go.transform
            .DOShakePosition(_shakeDuration, _shakeStrength, _shakeVibrato, 90f, false, true)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                if (go) go.transform.position = origin;
                _shaking.Remove(go);
            });

        yield return new WaitForSecondsRealtime(_shakeDuration);
    }

    #endregion

    #region Helpers

    void SetHeldVisible(bool visible)
    {
        if (_held == null) return;
        foreach (var r in _held.GetComponentsInChildren<Renderer>())
            r.enabled = visible;
    }

    static void SetLayerRecursive(GameObject go, int layer)
    {
        if (layer < 0) return;
        go.layer = layer;
        foreach (Transform child in go.transform)
            SetLayerRecursive(child.gameObject, layer);
    }

    static int GetFirstLayerInMask(LayerMask mask)
    {
        for (int i = 0; i < 32; i++)
            if ((mask.value & (1 << i)) != 0) return i;
        return -1;
    }

    #endregion

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (!_held || !Application.isPlaying) return;

        var ray = CenterRay();
        Gizmos.color = _lockedSlot ? Color.green : Color.cyan;
        Gizmos.DrawRay(ray.origin, ray.direction * _lookRayDistance);

        if (_lockedSlot)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(_held.transform.position, _lockedSlot.transform.position);

            var col = _held.GetComponentInChildren<Collider>();
            if (col != null)
            {
                Gizmos.color = _isBlockedByOverlap ? Color.red : Color.green;
                Gizmos.matrix = Matrix4x4.TRS(_snapTargetPos, _snapTargetRot, Vector3.one);
                Gizmos.DrawWireCube(Vector3.zero, col.bounds.extents * _overlapShrink * 2f);
                Gizmos.matrix = Matrix4x4.identity;
            }
        }
    }
#endif
}

// ── GhostMaterialSet ─────────────────────────────────────────────────────────
public sealed class GhostMaterialSet
{
    Renderer[] _renderers;
    Material[] _saved;
    Material _mat;
    Color _defaultColor; // the building's own color at half alpha — used to reset tint

    static Material CreateTransparentCopy(Material source, Color color)
    {
        var m = new Material(source);
        m.SetFloat("_Mode", 3);
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.DisableKeyword("_ALPHATEST_ON");
        m.EnableKeyword("_ALPHABLEND_ON");
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = 3000;
        m.color = color;
        return m;
    }

    public void Apply(Component target, Color? color = null)
    {
        if (target == null) return;

        _renderers = target.GetComponentsInChildren<Renderer>();
        if (_renderers.Length == 0) return;

        // Save all original materials before replacing
        int total = 0;
        foreach (var r in _renderers) total += r.sharedMaterials.Length;
        _saved = new Material[total];
        int idx = 0;
        foreach (var r in _renderers)
            foreach (var m in r.sharedMaterials)
                _saved[idx++] = m;

        var src = _renderers[0].sharedMaterial;
        if (src == null) return;

        // Derive default ghost color from the source material — same hue, half alpha
        // This is what the building looks like while held with no slot tint applied
        _defaultColor = new Color(src.color.r, src.color.g, src.color.b, 0.5f);

        _mat = CreateTransparentCopy(src, color ?? _defaultColor);

        foreach (var r in _renderers)
        {
            var mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = _mat;
            r.materials = mats;
        }
    }

    // Override ghost color for slot feedback (green / red / yellow)
    public void SetColor(Color c)
    {
        if (_mat) _mat.color = c;
    }

    // Reset ghost back to the building's own default color (clears slot tint)
    public void RestoreColor()
    {
        if (_mat) _mat.color = _defaultColor;
    }

    // Restore all original materials to all renderers
    public void Restore()
    {
        if (_renderers == null || _saved == null) return;
        int idx = 0;
        foreach (var r in _renderers)
        {
            if (!r) { idx += r ? r.sharedMaterials.Length : 1; continue; }
            var mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++)
                mats[i] = idx < _saved.Length ? _saved[idx++] : null;
            r.materials = mats;
        }
    }

    // Restore materials and free the ghost material from memory
    public void Cleanup()
    {
        Restore();
        if (_mat) { UnityEngine.Object.Destroy(_mat); _mat = null; }
        _renderers = null;
        _saved = null;
    }
}