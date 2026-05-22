using UnityEngine;

public class ExpOrbDrop : BaseDropItem
{
    [HideInInspector] public float expAmount;
    [HideInInspector] public Color orbColor;

    static readonly Color LightColor = new Color(0.678f, 0.847f, 0.902f);
    static readonly Color MediumColor = new Color(0.565f, 0.933f, 0.565f);
    static readonly Color HeavyColor = new Color(1.000f, 0.843f, 0.000f);

    Renderer _renderer;

    // FIX: Use Start or lazy-init instead of Awake so pooled objects are safe,
    // but Awake is actually fine here — just make sure ItemDropManager sets
    // expAmount AFTER calling OnSpawn(), not before.
    void Awake() => _renderer = GetComponentInChildren<Renderer>();

    protected override void OnSpawnSetup()
    {
        orbColor = itemId switch
        {
            "ExpOrb_Light" => LightColor,
            "ExpOrb_Medium" => MediumColor,
            "ExpOrb_Heavy" => HeavyColor,
            _ => Color.white
        };
        ApplyColor();
    }

    protected override void OnCollected()
    {
        // FIX: Log exactly what's happening so you can diagnose in the Console
        var stats = PlayerStatsManager.Instance;

        if (stats == null)
        {
            Debug.LogError("[ExpOrbDrop] PlayerStatsManager.Instance is null! " +
                           "Make sure PlayerStatsManager exists in the scene.");
            ReturnToPool();
            return;
        }

        if (expAmount <= 0f)
        {
            Debug.LogWarning($"[ExpOrbDrop] expAmount is {expAmount} on '{itemId}'. " +
                             "ItemDropManager never set it, or set it before OnSpawn().");
        }

        Debug.Log($"[ExpOrbDrop] Collected '{itemId}', granting {expAmount} EXP.");
        stats.GainExp(expAmount);
        ReturnToPool();
    }

    void ApplyColor()
    {
        if (_renderer == null) return;
        var mpb = new MaterialPropertyBlock();
        _renderer.GetPropertyBlock(mpb);
        mpb.SetColor("_Color", orbColor);
        _renderer.SetPropertyBlock(mpb);
    }
}