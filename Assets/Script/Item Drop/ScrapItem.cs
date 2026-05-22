using UnityEngine;

public class ScrapItem : BaseDropItem
{
    [Header("Audio")]
    [SerializeField] SoundDefinition _collectSound;
    protected override void OnCollected()
    {
        if (_collectSound != null)
            AudioSoundManager.Play(_collectSound, transform.position);
        PlayerStatsManager.Instance?.AddScrap(1);
        ReturnToPool();
    }
}