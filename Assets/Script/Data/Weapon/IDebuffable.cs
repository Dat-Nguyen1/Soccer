/// <summary>
/// Implement this on any enemy that can receive status debuffs from upgraded turrets.
/// Enemies that don't implement this simply won't be affected by debuffs — no null-check
/// sprawl needed in bullet / turret code.
/// </summary>
public interface IDebuffable
{
    /// <summary>
    /// Apply a movement-speed slow.
    /// </summary>
    /// <param name="multiplier">Speed multiplier (0 = full stop, 0.5 = half speed).</param>
    /// <param name="duration">How long the slow lasts in seconds.</param>
    void ApplySlow(float multiplier, float duration);

    /// <summary>
    /// Apply damage-over-time fire debuff.
    /// </summary>
    /// <param name="damagePerSecond">Damage dealt each second.</param>
    /// <param name="duration">Total burn duration in seconds.</param>
    void ApplyBurn(float damagePerSecond, float duration);
}