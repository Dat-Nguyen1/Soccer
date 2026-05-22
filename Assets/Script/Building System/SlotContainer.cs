using System.Collections.Generic;
using UnityEngine;

public class SlotContainer : MonoBehaviour
{
    [SerializeField] List<PlacementSlot> _slots = new();
    public IReadOnlyList<PlacementSlot> Slots => _slots;

    public void Register(PlacementSlot slot) { if (!_slots.Contains(slot)) _slots.Add(slot); }
    public void Unregister(PlacementSlot slot) { _slots.Remove(slot); }

    public PlacementSlot FindBestSlot(EquipmentBase equipment, float maxDist)
    {
        PlacementSlot best = null;
        float bestSq = maxDist * maxDist;
        foreach (var slot in _slots)
        {
            if (slot == null || slot.IsOccupied) continue;
            if (!equipment.IsCompatibleWith(slot)) continue;
            float dSq = (slot.transform.position - equipment.transform.position).sqrMagnitude;
            if (dSq < bestSq) { bestSq = dSq; best = slot; }
        }
        return best;
    }

    public List<PlacementSlot> GetFreeSlots()
    {
        var free = new List<PlacementSlot>();
        foreach (var s in _slots)
            if (s != null && !s.IsOccupied) free.Add(s);
        return free;
    }
}