// IDamageable.cs
/// <summary>
/// Implement on any MonoBehaviour that can be instantly killed on contact.
/// DartProjectile calls this when the hit object is on the damage layer.
/// </summary>
public interface IDamageable
{
    void InstantKill();
}