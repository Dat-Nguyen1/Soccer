// PlayerEventController.cs
using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PlayerEventController : MonoBehaviour
{


    public Transform footStepEffect;
    [SerializeField] private SoundDefinition footstepDefault;
    [SerializeField] private EffectDefinition effectDefault;

    // Called by Animation Event
    public void OnFootstep()
    {
        AudioSoundManager.Play(footstepDefault, transform.position);
        //EffectManager.Play(effectDefault, footStepEffect.transform.position);
    }
}