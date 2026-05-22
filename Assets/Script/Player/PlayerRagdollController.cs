using UnityEngine;
using System.Collections;
using DitzelGames.FastIK;

/// <summary>
/// Death sequence for a procedural FABRIK-animated character:
///   1. Disables BodyController + LegControllers + FastIKFabric solvers
///   2. Releases bone Rigidbodies into physics (ragdoll)
///   3. Fires OnDeathSequenceComplete after delay so GameManager can show Game Over
///
/// NOTE: Escape pod launch is now handled by PlayerStatsManager.HandleDeath()
///       before this controller is invoked.
/// </summary>
public class PlayerRagdollController : MonoBehaviour
{
    [System.Serializable]
    public class RagdollBone
    {
        [Tooltip("Rigidbody on this bone.")]
        public Rigidbody rigidbody;

        [Tooltip("Collider on this bone — auto-found from Rigidbody's GameObject if left empty.")]
        public Collider collider;
    }

    [Header("Procedural Animation")]
    [Tooltip("BodyController that coordinates leg stepping — disabled on death.")]
    [SerializeField] BodyController _bodyController;

    [Tooltip("All FastIKFabric solvers in the skeleton — disabled so they stop overwriting bone transforms.")]
    [SerializeField] FastIKFabric[] _ikSolvers;

    [Tooltip("All LegControllers — disabled on death.")]
    [SerializeField] LegController[] _legControllers;

    [Header("Ragdoll Bones")]
    [Tooltip("Every bone Rigidbody that should go limp. Must have a Collider sibling.")]
    [SerializeField] RagdollBone[] _bones;

    [Tooltip("The root Rigidbody on the character controller — made kinematic so it stops fighting ragdoll bones.")]
    [SerializeField] Rigidbody _rootRigidbody;

    [Header("Timing")]
    [Tooltip("Total seconds from death trigger to Game Over panel appearing. Should be long enough to see the pod fly.")]
    [SerializeField] float _gameOverDelay = 3.5f;

    /// <summary>
    /// GameManager subscribes here to know when to transition to GameOver state.
    /// </summary>
    public event System.Action OnDeathSequenceComplete;

    bool _triggered = false;

    // ── Unity ─────────────────────────────────────────────────────────────────

    void Awake()
    {
        // All ragdoll bones start kinematic — physics drives nothing during normal play
        SetRagdollKinematic(true);
    }

    // ── Public API ────────────────────────────────────────────────────────────

    /// <summary>Called by PlayerStatsManager.HandleDeath().</summary>
    public void TriggerDeath()
    {
        if (_triggered) return;
        _triggered = true;
        StartCoroutine(DeathSequence());
    }

    // ── Death sequence ────────────────────────────────────────────────────────

    IEnumerator DeathSequence()
    {
        // ── 1. Freeze player input & movement ─────────────────────────────────
        var movement = GetComponent<PlayerMovement>();
        if (movement != null)
        {
            movement.SetPaused(true);
            movement.SetKinematic(true);
        }

        // Silence the root Rigidbody so it doesn't fight ragdoll bones
        if (_rootRigidbody != null)
        {
            _rootRigidbody.linearVelocity = Vector3.zero;
            _rootRigidbody.angularVelocity = Vector3.zero;
            _rootRigidbody.isKinematic = true;
        }

        // ── 2. Stop procedural animation (order matters!) ─────────────────────

        // Stop BodyController first — it calls ForceStep / SetBlocked each frame
        if (_bodyController != null)
            _bodyController.enabled = false;

        // Stop LegControllers — they move IK targets each frame
        foreach (var lc in _legControllers)
            if (lc != null) lc.enabled = false;

        // Stop FastIKFabric solvers LAST — they run in LateUpdate and would snap
        // bone transforms back the moment we release the Rigidbodies if still active
        foreach (var ik in _ikSolvers)
            if (ik != null) ik.enabled = false;

        // Wait for the final LateUpdate to complete before physics takes over
        yield return new WaitForEndOfFrame();

        // ── 3. Release ragdoll physics ────────────────────────────────────────
        SetRagdollKinematic(false);

        // ── 4. Wait for cinematic beat, then signal completion ─────────────────
        yield return new WaitForSeconds(_gameOverDelay);

        OnDeathSequenceComplete?.Invoke();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    void SetRagdollKinematic(bool kinematic)
    {
        foreach (var bone in _bones)
        {
            if (bone?.rigidbody == null) continue;

            bone.rigidbody.isKinematic = kinematic;

            // Auto-find collider on the same GameObject if not manually assigned
            var col = bone.collider != null
                ? bone.collider
                : bone.rigidbody.GetComponent<Collider>();

            if (col != null) col.enabled = !kinematic;
        }
    }

    // ── Editor context menu helpers ───────────────────────────────────────────
#if UNITY_EDITOR
    [ContextMenu("Auto-Collect Bones From Children")]
    void AutoCollectBones()
    {
        var rbs = GetComponentsInChildren<Rigidbody>();
        var list = new System.Collections.Generic.List<RagdollBone>();
        foreach (var rb in rbs)
        {
            if (rb == _rootRigidbody) continue;
            list.Add(new RagdollBone
            {
                rigidbody = rb,
                collider = rb.GetComponent<Collider>()
            });
        }
        _bones = list.ToArray();
        UnityEditor.EditorUtility.SetDirty(this);
        Debug.Log($"[PlayerRagdollController] Auto-collected {_bones.Length} bones.");
    }

    [ContextMenu("Auto-Collect IK Solvers From Children")]
    void AutoCollectIKSolvers()
    {
        _ikSolvers = GetComponentsInChildren<FastIKFabric>();
        UnityEditor.EditorUtility.SetDirty(this);
        Debug.Log($"[PlayerRagdollController] Auto-collected {_ikSolvers.Length} IK solvers.");
    }

    [ContextMenu("Auto-Collect Leg Controllers From Children")]
    void AutoCollectLegControllers()
    {
        _legControllers = GetComponentsInChildren<LegController>();
        UnityEditor.EditorUtility.SetDirty(this);
        Debug.Log($"[PlayerRagdollController] Auto-collected {_legControllers.Length} leg controllers.");
    }
#endif
}