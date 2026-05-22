using UnityEngine;

public class BodyController : MonoBehaviour
{
    [System.Serializable]
    public class LegEntry
    {
        public LegController legController;
        public bool active = true;
    }

    [Header("Legs  (0=FR, 1=FL, 2=BR, 3=BL)")]
    public LegEntry[] legs = new LegEntry[4];

    [Header("Step Settings")]
    public float stepDistance = 0.4f;
    public float stepHeight = 0.2f;
    public float stepDuration = 0.2f;
    public AnimationCurve stepHeightCurve = new AnimationCurve(
        new Keyframe(0f, 0f),
        new Keyframe(0.5f, 1f),
        new Keyframe(1f, 0f));

    // Diagonal pairs: group 0 = FR(0)+BL(3), group 1 = FL(1)+BR(2)
    static readonly int[][] DiagonalGroups = {
        new[] { 0, 3 },
        new[] { 1, 2 }
    };

    int _activeGroup = 0;
    bool _groupStepping = false;

    void Awake() => PushSettingsToLegs();

    void Update() => TickZigzag();

    void TickZigzag()
    {
        // Wait for current stepping group to fully finish
        if (_groupStepping)
        {
            bool anyStillMoving = false;
            foreach (int i in DiagonalGroups[_activeGroup])
            {
                if (!IsLegValid(i)) continue;
                if (legs[i].legController.IsStepping)
                {
                    anyStillMoving = true;
                    break;
                }
            }

            if (anyStillMoving) return;

            // Group finished — switch to other group
            _groupStepping = false;
            _activeGroup = 1 - _activeGroup;
        }

        // Check if any leg in the new active group needs a step
        bool anyNeedsStep = false;
        foreach (int i in DiagonalGroups[_activeGroup])
        {
            if (!IsLegValid(i)) continue;
            if (NeedsStep(i)) { anyNeedsStep = true; break; }
        }

        if (!anyNeedsStep) return;

        // Block resting group
        int restGroup = 1 - _activeGroup;
        foreach (int i in DiagonalGroups[restGroup])
        {
            if (IsLegValid(i))
                legs[i].legController.SetBlocked(true);
        }

        // Unblock and trigger active group
        foreach (int i in DiagonalGroups[_activeGroup])
        {
            if (!IsLegValid(i)) continue;
            legs[i].legController.SetBlocked(false);
            if (NeedsStep(i))
                legs[i].legController.ForceStep();
        }

        _groupStepping = true;
    }

    bool NeedsStep(int i)
    {
        var lc = legs[i].legController;
        if (lc.stepTarget == null) return false;
        return Vector3.Distance(lc.CurrentFootPosition,
                                lc.StepGoal) > stepDistance * 0.8f;
    }

    bool IsLegValid(int i) =>
        i >= 0 && i < legs.Length &&
        legs[i].active &&
        legs[i].legController != null;

    public void SetLegActive(int index, bool on)
    {
        if (index < 0 || index >= legs.Length) return;
        legs[index].active = on;

        var lc = legs[index].legController;
        if (lc == null) return;
        lc.enabled = on;

        var solver = lc.GetComponent<MultiBoneIK>();
        if (solver != null) solver.SetActive(on);
    }

    void PushSettingsToLegs()
    {
        foreach (var entry in legs)
        {
            if (entry?.legController == null) continue;
            entry.legController.stepDistance = stepDistance;
            entry.legController.stepHeight = stepHeight;
            entry.legController.stepDuration = stepDuration;
            entry.legController.stepHeightCurve = stepHeightCurve;
        }
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (!Application.isPlaying) return;
        PushSettingsToLegs();
    }
#endif
}