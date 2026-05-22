using System.Collections.Generic;
using UnityEngine;

public class PlacementSlot : MonoBehaviour
{
    static readonly List<PlacementSlot> _all = new();
    public static IReadOnlyList<PlacementSlot> All => _all;

    [Tooltip("Tags this slot accepts. 'any' accepts everything.")]
    [SerializeField] string[] slotTags = { "any" };

    [Header("Snap Raycast")]
    [Tooltip("Radius of the trigger sphere collider used for camera-ray snapping.")]
    [SerializeField] float _snapColliderRadius = 0.5f;

    public EquipmentBase OccupyingEquipment { get; private set; }
    public SlotContainer OwnerContainer { get; private set; }
    public EquipmentBase OwnerEquipment => OwnerContainer?.GetComponent<EquipmentBase>();
    public bool IsOccupied => OccupyingEquipment != null;

    void Awake()
    {
        OwnerContainer = GetComponentInParent<SlotContainer>();
        if (OwnerContainer == null)
            Debug.LogWarning($"[PlacementSlot] '{name}' has no SlotContainer in parent.", this);

        EnsureSnapCollider();
    }

    /// <summary>
    /// Adds a trigger SphereCollider sized to _snapColliderRadius if this
    /// GameObject has no trigger collider already. The collider is only used
    /// by BuildingPlacementController's centre-ray slot detection; it does
    /// not interfere with physics because it is a trigger.
    /// </summary>
    void EnsureSnapCollider()
    {
        // Check whether any existing collider on THIS object is already a trigger
        foreach (var col in GetComponents<Collider>())
        {
            if (col.isTrigger) return; // already have one — nothing to do
        }

        var sphere = gameObject.AddComponent<SphereCollider>();
        sphere.isTrigger = true;
        sphere.radius = _snapColliderRadius;
    }

    void OnEnable()
    {
        _all.Add(this);
        OwnerContainer?.Register(this);
    }

    void OnDisable()
    {
        _all.Remove(this);
        OwnerContainer?.Unregister(this);
    }

    public bool AcceptsTag(string tag)
    {
        foreach (var t in slotTags)
            if (t.Equals(tag, System.StringComparison.OrdinalIgnoreCase) ||
                t.Equals("any", System.StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    public bool TryOccupy(EquipmentBase equipment)
    {
        if (IsOccupied || !equipment.IsCompatibleWith(this)) return false;
        OccupyingEquipment = equipment;

        Vector3 snapPos = transform.position +
                          transform.TransformDirection(equipment.snapOffset);
        Quaternion snapRot = transform.rotation *
                             Quaternion.Euler(equipment.snapRotationOffset);

        equipment.transform.SetPositionAndRotation(snapPos, snapRot);
        equipment.transform.SetParent(transform, worldPositionStays: true);
        equipment.OnSnappedToSlot(this);
        return true;
    }

    public bool OccupyNoMove(EquipmentBase equipment)
    {
        if (IsOccupied || !equipment.IsCompatibleWith(this)) return false;
        OccupyingEquipment = equipment;
        equipment.transform.SetParent(transform, worldPositionStays: true);
        equipment.OnSnappedToSlot(this);
        return true;
    }

    public void Release()
    {
        if (!IsOccupied) return;
        var eq = OccupyingEquipment;
        OccupyingEquipment = null;
        eq.transform.SetParent(null);
        eq.OnRemovedFromSlot();
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        Gizmos.color = IsOccupied
            ? new Color(1f, 0.3f, 0.3f, 0.6f)
            : new Color(0f, 1f, 0.4f, 0.5f);
        Gizmos.DrawSphere(transform.position, 0.18f);
        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(transform.position, transform.forward * 0.35f);

        // Show snap collider radius in editor
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.15f);
        Gizmos.DrawWireSphere(transform.position, _snapColliderRadius);
    }
#endif
}