using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public abstract class EquipmentBase : MonoBehaviour
{
    public static readonly HashSet<EquipmentBase> AllPlaced = new();

    // ── Clear stale refs before each new scene's Awake runs ──────────────────
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void RegisterSceneUnloadCallback()
    {
        SceneManager.sceneUnloaded += _ => AllPlaced.Clear();
    }

    [Header("Config")]
    public EquipmentData equipmentData;

    [Header("Snap Offsets")]
    public Vector3 snapOffset = Vector3.zero;
    public Vector3 snapRotationOffset = Vector3.zero;

    [Header("Placement")]
    [Tooltip("Enable on prefabs that are permanent world fixtures (base platforms, etc.).")]
    [SerializeField] bool _worldAnchored = false;

    [HideInInspector] public PlacementSlot OccupiedSlot;
    public bool IsPickupable { get; set; } = false;
    public bool IsAttachedToSlot => OccupiedSlot != null;
    public bool IsPlaced => _worldAnchored || IsAttachedToSlot;

    // ── Rigidbody helpers ─────────────────────────────────────────────────────

    public void FreezePhysics()
    {
        var rb = GetComponent<Rigidbody>();
        if (rb == null) return;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezeAll;
        rb.Sleep();
    }

    public void UnfreezePhysics()
    {
        var rb = GetComponent<Rigidbody>();
        if (rb == null) return;
        rb.constraints = RigidbodyConstraints.None;
        rb.isKinematic = false;
        rb.useGravity = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
    }

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    void OnEnable()
    {
        if (IsAttachedToSlot || _worldAnchored)
            FreezePhysics();
    }

    protected virtual void Start()
    {
        if (_worldAnchored)
        {
            AllPlaced.Add(this);
            IsPickupable = true;
            FreezePhysics();
        }
    }

    protected virtual void OnDestroy()
    {
        AllPlaced.Remove(this);                            // ← always clean up
        PlayerBuildingManager.Instance?.Unregister(this);
    }

    // ── Abstract / Tick ───────────────────────────────────────────────────────

    protected abstract void OnTick(float dt);
    public void Tick(float dt) => OnTick(dt);

    // ── Slot callbacks ────────────────────────────────────────────────────────

    public virtual void OnSnappedToSlot(PlacementSlot slot)
    {
        OccupiedSlot = slot;
        AllPlaced.Add(this);                               // ← add when placed
        PlayerBuildingManager.Instance?.Register(this);
        IsPickupable = true;
        FreezePhysics();
    }

    public virtual void OnRemovedFromSlot()
    {
        OccupiedSlot = null;
        IsPickupable = false;
        AllPlaced.Remove(this);                            // ← remove when picked up
        PlayerBuildingManager.Instance?.Unregister(this);
    }

    // ── World anchor ──────────────────────────────────────────────────────────

    public void SetWorldAnchored(bool anchored)
    {
        _worldAnchored = anchored;
        if (anchored)
        {
            AllPlaced.Add(this);                           // ← add when anchored
            PlayerBuildingManager.Instance?.Register(this);
            IsPickupable = true;
            FreezePhysics();
        }
        else if (!IsAttachedToSlot)
        {
            AllPlaced.Remove(this);                        // ← remove when unanchored
            PlayerBuildingManager.Instance?.Unregister(this);
        }
    }

    // ── Compatibility ─────────────────────────────────────────────────────────

    public bool IsCompatibleWith(PlacementSlot slot)
    {
        string[] tags = GetCompatibleSlotTags();
        if (tags == null || tags.Length == 0) return true;
        foreach (string tag in tags)
            if (slot.AcceptsTag(tag)) return true;
        return false;
    }

    protected virtual string[] GetCompatibleSlotTags()
        => equipmentData?.compatibleSlotTags;

    // ── Slot container helper ─────────────────────────────────────────────────

    public bool HasOccupiedSlots
    {
        get
        {
            var container = GetComponent<SlotContainer>();
            if (container == null) return false;
            foreach (var slot in container.Slots)
                if (slot != null && slot.IsOccupied) return true;
            return false;
        }
    }
}