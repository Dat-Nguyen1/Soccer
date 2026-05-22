using System.Collections.Generic;
using UnityEngine;

public class SlotHighlightManager : MonoBehaviour
{
    public static SlotHighlightManager Instance { get; private set; }

    [Header("Shader Settings")]
    [SerializeField] string _outlineBoolProperty = "_OutlineEnabled";
    [SerializeField] float _outlineScale = 1f;

    readonly List<SlotOutlineController> _active = new();

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    public void Activate(EquipmentBase held)
    {
        Deactivate();
        if (held == null) return;

        foreach (var slot in PlacementSlot.All)
        {
            if (slot == null) continue;
            if (slot.IsOccupied) continue;
            if (!held.IsCompatibleWith(slot)) continue;

            var outline = slot.GetComponent<SlotOutlineController>();
            if (outline == null) continue;

            outline.Show(_outlineBoolProperty, _outlineScale);
            _active.Add(outline);
        }
    }

    public void Deactivate()
    {
        foreach (var outline in _active)
            if (outline != null) outline.Hide(_outlineBoolProperty);

        _active.Clear();
    }
}