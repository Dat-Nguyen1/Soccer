using UnityEngine;
using System;

/// <summary>
/// PlayerIKController — central settings hub for all leg IK and stepping.
///
/// Gait groups control the zigzag pattern:
///   Group A (indices 0,3) = Front-Right + Back-Left  → step together
///   Group B (indices 1,2) = Front-Left  + Back-Right → step together
///
/// Group A steps, then Group B steps — diagonal pairs alternate like a real spider.
///
/// Legs list order assumed: [0] FR, [1] FL, [2] BR, [3] BL
/// Change gaitGroup[] assignments below if your order differs.
/// </summary>
public class PlayerIKController : MonoBehaviour
{
    // ── Leg entry ─────────────────────────────────────────────────────────────
    [Serializable]
    public class LegEntry
    {
        [Tooltip("The GameObject that has MultiBoneIK + FootTarget.")]
        public FootTarget footTarget;

        [Tooltip("0 = Group A (FR+BL),  1 = Group B (FL+BR). " +
                 "Diagonal pairs should share the same group.")]
        public int gaitGroup = 0;

        [HideInInspector] public bool active = true;
    }

    // ── Step settings ─────────────────────────────────────────────────────────
    [Serializable]
    public class StepSettings
    {
        public float stepDistance = 0.4f;
        public AnimationCurve stepDistanceCurve = AnimationCurve.Linear(0, 1, 1, 1);

        public float stepHeight = 0.2f;
        public AnimationCurve stepHeightCurve = AnimationCurve.Linear(0, 1, 1, 1);

        public float stepSpeed = 8f;
        public AnimationCurve stepSpeedCurve = AnimationCurve.Linear(0, 1, 1, 1);

        public float stepCooldown = 0.1f;
        public AnimationCurve stepCooldownCurve = AnimationCurve.Linear(0, 1, 1, 1);
    }

    // ── IK settings ───────────────────────────────────────────────────────────
    [Serializable]
    public class IKSettings
    {
        [Range(0f, 1f)] public float positionWeight = 1f;
        [Range(0f, 1f)] public float rotationWeight = 1f;
        [Range(0f, 1f)] public float hintWeight = 1f;
        [Range(1, 30)] public int iterations = 10;
    }

    // ── Inspector ─────────────────────────────────────────────────────────────
    [Header("Legs  (FR=0, FL=1, BR=2, BL=3)")]
    public LegEntry[] legs = new LegEntry[4];

    [Header("Step Settings")]
    public StepSettings step = new StepSettings();

    [Header("IK Settings")]
    public IKSettings ik = new IKSettings();

    [Header("Gait")]
    [Tooltip("Block a gait group from stepping while the other group is mid-step.")]
    public bool useZigzagGait = true;

    // ── events ────────────────────────────────────────────────────────────────
    public event Action<int> OnLegCountChanged;

    // ── lifecycle ─────────────────────────────────────────────────────────────
    void Awake()
    {
        // Default gait groups for a 4-legged robot:
        // FR(0) + BL(3) = group 0,  FL(1) + BR(2) = group 1
        if (legs.Length == 4)
        {
            legs[0].gaitGroup = 0;  // FR
            legs[1].gaitGroup = 1;  // FL
            legs[2].gaitGroup = 1;  // BR
            legs[3].gaitGroup = 0;  // BL
        }

        PushSettingsToLegs();
    }

    void Update()
    {
        if (useZigzagGait)
            EnforceZigzagGait();
    }

    // ── public API ────────────────────────────────────────────────────────────

    public void SetLegActive(int index, bool on)
    {
        if (index < 0 || index >= legs.Length) return;
        legs[index].active = on;

        var ft = legs[index].footTarget;
        if (ft == null) return;
        ft.enabled = on;

        var solver = ft.GetComponent<MultiBoneIK>();
        if (solver != null) solver.SetActive(on);

        OnLegCountChanged?.Invoke(ActiveLegCount());
    }

    public void PushSettingsToLegs()
    {
        int count = legs.Length;
        for (int i = 0; i < count; i++)
        {
            if (legs[i]?.footTarget == null) continue;

            float t = count > 1 ? (float)i / (count - 1) : 0f;
            FootTarget ft = legs[i].footTarget;

            ft.stepDistance = step.stepDistance * step.stepDistanceCurve.Evaluate(t);
            ft.stepHeight = step.stepHeight * step.stepHeightCurve.Evaluate(t);
            ft.stepSpeed = step.stepSpeed * step.stepSpeedCurve.Evaluate(t);
            ft.stepCooldown = step.stepCooldown * step.stepCooldownCurve.Evaluate(t);

            MultiBoneIK solver = ft.GetComponent<MultiBoneIK>();
            if (solver == null) continue;
            solver.positionWeight = ik.positionWeight;
            solver.rotationWeight = ik.rotationWeight;
            solver.hintWeight = ik.hintWeight;
            solver.iterations = ik.iterations;
        }
    }

    // ── private ───────────────────────────────────────────────────────────────

    void EnforceZigzagGait()
    {
        // Check which gait groups are currently stepping
        bool group0stepping = false;
        bool group1stepping = false;

        for (int i = 0; i < legs.Length; i++)
        {
            if (!legs[i].active || legs[i].footTarget == null) continue;
            if (!legs[i].footTarget.IsStepping) continue;

            if (legs[i].gaitGroup == 0) group0stepping = true;
            else group1stepping = true;
        }

        // Block the opposite group from starting a new step
        for (int i = 0; i < legs.Length; i++)
        {
            if (!legs[i].active || legs[i].footTarget == null) continue;

            bool myGroupBlocked = legs[i].gaitGroup == 0 ? group1stepping : group0stepping;

            // Never interrupt a foot already mid-air
            if (legs[i].footTarget.IsStepping)
                legs[i].footTarget.enabled = true;
            else
                legs[i].footTarget.enabled = !myGroupBlocked;
        }
    }

    int ActiveLegCount()
    {
        int n = 0;
        foreach (var l in legs) if (l.active) n++;
        return n;
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (!Application.isPlaying) return;
        PushSettingsToLegs();
    }
#endif
}