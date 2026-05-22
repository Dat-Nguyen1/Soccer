using UnityEngine;

/// <summary>
/// Tree prop: on destruction the normal model is swapped for the damaged model.
/// The GameObject stays in the world (fallen/broken tree persists).
/// Drops an item on destruction. Knockback is handled by WorldPropItem.
///
/// Hierarchy:   Tree  [TreeProp + Collider]
///                ├─ PropModel      (healthy tree mesh, enabled by default)
///                └─ DamagedModel   (broken/fallen mesh, disabled by default)
/// </summary>
public class TreeProp : WorldPropItem
{
    [Header("Audio")]
    [Tooltip("Sound played at the tree's position when it is destroyed.")]
    [SerializeField] SoundDefinition _destroySound;

    protected override void OnPropDestroyed()
    {
        if (_destroySound != null)
            AudioSoundManager.Play(_destroySound, transform.position);

        ActivateDamagedModel();
    }
}