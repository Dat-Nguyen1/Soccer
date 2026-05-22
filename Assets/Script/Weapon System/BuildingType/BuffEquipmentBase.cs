// BuffEquipmentBase.cs
using DG.Tweening;
using UnityEngine;

public abstract class BuffEquipmentBase : EquipmentBase
{
    [System.Serializable]
    public class PartAnimationConfig
    {
        public enum AnimationType { None, ContinuousRotation, Oscillation }

        public Transform part;
        public AnimationType animationType = AnimationType.None;

        [Header("Continuous Rotation")]
        public Vector3 rotationSpeed = new Vector3(0, 180f, 0); // degrees/sec

        [Header("Oscillation (ping-pong)")]
        public Vector3 oscillationAmplitude = new Vector3(0, 45f, 0);
        public float oscillationFrequency = 0.5f; // cycles/sec

        [System.NonSerialized] public Tween activeTween;
        [System.NonSerialized] public Quaternion baseRotation;
        [System.NonSerialized] public bool baseRotationCaptured;
    }

    [Header("Buff")]
    [SerializeField] BuildingBuffData _buffData;
    public BuildingBuffData buffData => _buffData;

    [HideInInspector] public bool _buffActive;
    public bool IsBuffActive => _buffActive;

    private PartAnimationConfig[] _animConfigs;

    // ── Subclass hook ─────────────────────────────────────────────────────────
    protected override void OnTick(float dt) { }
    protected virtual PartAnimationConfig[] GetAnimationConfigs() => null;

    // ── Unity lifecycle ───────────────────────────────────────────────────────

    protected override void Start()
    {
        base.Start();

        _animConfigs = GetAnimationConfigs();
        if (_animConfigs == null) return;

        foreach (var cfg in _animConfigs)
        {
            if (cfg.part == null) continue;
            cfg.baseRotation = cfg.part.localRotation;
            cfg.baseRotationCaptured = true;
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        KillAllTweens();
    }

    // ── Slot callbacks ────────────────────────────────────────────────────────

    public override void OnSnappedToSlot(PlacementSlot slot)
    {
        base.OnSnappedToSlot(slot);
        ApplyBuff();
        StartAnimations();
    }

    public override void OnRemovedFromSlot()
    {
        RevertBuff();
        StopAnimations();
        base.OnRemovedFromSlot();
    }

    // ── Buff ──────────────────────────────────────────────────────────────────

    public void RevertBuffIfActive() => RevertBuff();

    void ApplyBuff()
    {
        if (_buffActive || _buffData == null) return;
        _buffActive = true;
        ModifyStats(1);
    }

    void RevertBuff()
    {
        if (!_buffActive || _buffData == null) return;
        _buffActive = false;
        ModifyStats(-1);
    }

    void ModifyStats(int sign)
    {
        var stats = PlayerStatsManager.Instance;
        var move = PlayerMovement.Instance;

        if (stats != null)
        {
            if (_buffData.energy != 0) stats.AddEnergy(sign * _buffData.energy);
            if (_buffData.maxHealth != 0) stats.IncreaseMaxHealth(sign * _buffData.maxHealth);
        }

        if (move != null)
        {
            if (_buffData.moveSpeed != 0f) move.AddSpeed(sign * _buffData.moveSpeed);
            if (_buffData.knockbackResistance != 0f) move.AddKnockbackResistance(sign * _buffData.knockbackResistance);
        }
    }

    // ── DOTween animation ─────────────────────────────────────────────────────

    void StartAnimations()
    {
        if (_animConfigs == null) return;

        foreach (var cfg in _animConfigs)
        {
            if (cfg.part == null || cfg.animationType == PartAnimationConfig.AnimationType.None)
                continue;

            cfg.activeTween?.Kill();

            switch (cfg.animationType)
            {
                case PartAnimationConfig.AnimationType.ContinuousRotation:
                    StartContinuousRotation(cfg);
                    break;

                case PartAnimationConfig.AnimationType.Oscillation:
                    StartOscillation(cfg);
                    break;
            }
        }
    }

    static void StartContinuousRotation(PartAnimationConfig cfg)
    {
        // Pick the dominant axis and derive one full-revolution duration.
        float maxDeg = Mathf.Max(
            Mathf.Abs(cfg.rotationSpeed.x),
            Mathf.Abs(cfg.rotationSpeed.y),
            Mathf.Abs(cfg.rotationSpeed.z));

        if (maxDeg <= 0f) return;

        float duration = 360f / maxDeg;

        // Determine end-rotation euler (one full turn on the correct axis).
        Vector3 endEuler = cfg.rotationSpeed.normalized * 360f;

        cfg.activeTween = cfg.part
            .DOLocalRotate(endEuler, duration, RotateMode.LocalAxisAdd)
            .SetEase(Ease.Linear)
            .SetLoops(-1, LoopType.Restart)
            .SetUpdate(UpdateType.Normal);
    }

    static void StartOscillation(PartAnimationConfig cfg)
    {
        if (!cfg.baseRotationCaptured) return;

        float halfPeriod = cfg.oscillationFrequency > 0f
            ? 0.5f / cfg.oscillationFrequency
            : 1f;

        Quaternion peakRotation = cfg.baseRotation *
            Quaternion.Euler(cfg.oscillationAmplitude);

        cfg.activeTween = cfg.part
            .DOLocalRotateQuaternion(peakRotation, halfPeriod)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(UpdateType.Normal);
    }

    void StopAnimations()
    {
        KillAllTweens();

        if (_animConfigs == null) return;
        foreach (var cfg in _animConfigs)
        {
            if (cfg.part != null && cfg.baseRotationCaptured)
                cfg.part.localRotation = cfg.baseRotation;
        }
    }

    void KillAllTweens()
    {
        if (_animConfigs == null) return;
        foreach (var cfg in _animConfigs)
        {
            cfg.activeTween?.Kill();
            cfg.activeTween = null;
        }
    }
}