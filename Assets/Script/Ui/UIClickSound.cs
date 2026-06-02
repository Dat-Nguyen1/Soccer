using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Drop onto any Button GameObject and assign a SoundDefinition.
/// Plays the sound via AudioSoundManager when the button is clicked.
/// No wiring needed — hooks itself automatically.
/// </summary>
[RequireComponent(typeof(Button))]
public class UIClickSound : MonoBehaviour
{
    [SerializeField] SoundDefinition _clickSound;

    void Awake()
    {
        if (_clickSound == null)
        {
            Debug.LogWarning($"[UIClickSound] No SoundDefinition assigned on {gameObject.name}.");
            return;
        }

        GetComponent<Button>().onClick.AddListener(PlayClick);
    }

    void PlayClick() => AudioSoundManager.Play2D(_clickSound);
}