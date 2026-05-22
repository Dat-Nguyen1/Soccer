using UnityEngine;

/// <summary>
/// GaitPhaseTable — pure data class, no MonoBehaviour.
///
/// Single responsibility: store and provide correct phase offsets,
/// prediction biases, and step threshold scales per leg per gait mode.
///
/// All gait science is centralised here. No other script contains
/// magic phase numbers.
///
/// Leg index convention (used everywhere):
///   0 = FR (Front Right)
///   1 = FL (Front Left)
///   2 = BR (Back Right)
///   3 = BL (Back Left)
///
/// Walk phase sequence (4-beat lateral, from robotics research):
///   FL(0.00) → BR(0.25) → FR(0.50) → BL(0.75)
///   One leg lifts at a time. 3 legs always grounded.
///
/// Trot phase sequence (2-beat diagonal):
///   FL+BR(0.00) → FR+BL(0.50)
/// </summary>
[System.Serializable]
public class GaitPhaseTable
{
    public enum GaitMode { Walk, Trot }

    [System.Serializable]
    public struct LegPhaseData
    {
        [Tooltip("Phase offset in [0..1] gait cycle.")]
        [Range(0f, 1f)]
        public float phaseOffset;

        [Tooltip("Extra prediction scale added on top of StepTarget.predictionScale. " +
                 "Rear legs use 0.2–0.4 to compensate for trailing body position.")]
        [Range(0f, 0.5f)]
        public float predictionBias;

        [Tooltip("Multiplier on step threshold. " +
                 "Rear legs use 0.7 so they step sooner and don't lag.")]
        [Range(0.5f, 1.2f)]
        public float stepThresholdScale;

        [Tooltip("Diagonal group used for emergency-step logic. " +
                 "0 = FR+BL group,  1 = FL+BR group.")]
        public int gaitGroup;
    }

    // ── Walk table ────────────────────────────────────────────────────────────

    static readonly LegPhaseData[] WalkTable = new LegPhaseData[4]
    {
        // index 0 — FR
        new LegPhaseData { phaseOffset = 0.50f, predictionBias = 0.00f,
                           stepThresholdScale = 1.00f, gaitGroup = 0 },
        // index 1 — FL
        new LegPhaseData { phaseOffset = 0.00f, predictionBias = 0.00f,
                           stepThresholdScale = 1.00f, gaitGroup = 1 },
        // index 2 — BR
        new LegPhaseData { phaseOffset = 0.25f, predictionBias = 0.30f,
                           stepThresholdScale = 0.70f, gaitGroup = 1 },
        // index 3 — BL
        new LegPhaseData { phaseOffset = 0.75f, predictionBias = 0.30f,
                           stepThresholdScale = 0.70f, gaitGroup = 0 },
    };

    // ── Trot table ────────────────────────────────────────────────────────────

    static readonly LegPhaseData[] TrotTable = new LegPhaseData[4]
    {
        // index 0 — FR
        new LegPhaseData { phaseOffset = 0.50f, predictionBias = 0.00f,
                           stepThresholdScale = 1.00f, gaitGroup = 1 },
        // index 1 — FL
        new LegPhaseData { phaseOffset = 0.00f, predictionBias = 0.00f,
                           stepThresholdScale = 1.00f, gaitGroup = 0 },
        // index 2 — BR
        new LegPhaseData { phaseOffset = 0.00f, predictionBias = 0.25f,
                           stepThresholdScale = 0.75f, gaitGroup = 0 },
        // index 3 — BL
        new LegPhaseData { phaseOffset = 0.50f, predictionBias = 0.25f,
                           stepThresholdScale = 0.75f, gaitGroup = 1 },
    };

    // ── API ───────────────────────────────────────────────────────────────────

    /// <summary>Returns phase data for one leg in the requested gait.</summary>
    public static LegPhaseData Get(GaitMode mode, int legIndex)
    {
        var table = mode == GaitMode.Walk ? WalkTable : TrotTable;
        return table[Mathf.Clamp(legIndex, 0, table.Length - 1)];
    }

    /// <summary>
    /// Returns true if <paramref name="cycle"/> is inside the swing window
    /// for the given phaseOffset and swingFraction, with wraparound.
    /// </summary>
    public static bool IsInSwingWindow(float cycle, float phaseOffset, float swingFraction)
    {
        float start = phaseOffset % 1f;
        float end = (phaseOffset + swingFraction) % 1f;

        return start < end
            ? cycle >= start && cycle < end
            : cycle >= start || cycle < end;   // wraps around 0
    }
}