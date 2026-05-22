using UnityEngine;

public class Log : BaseDropItem
{
    [Header("Audio")]
    [SerializeField] SoundDefinition _collectSound;

    protected override void OnCollected()
    {
        if (_collectSound != null)
            AudioSoundManager.Play(_collectSound, transform.position);

        PlayerStatsManager.Instance?.AddLog(1);
        ReturnToPool();
    }
}