using UnityEngine;

/// <summary>
/// Drop this anywhere in your gameplay scene.
/// On Start it tells SceneFadeTransition to fade OUT (reveal the scene).
/// The screen should already be black because LevelSelectionPanel faded IN
/// before loading this scene.
/// </summary>
public class GameplaySceneTransitionController : MonoBehaviour
{
    [Header("Fade-out delay (seconds after scene loads)")]
    [SerializeField] private float delayBeforeFadeOut = 0.1f;

    private void Start()
    {
        // Make sure the overlay is fully black before we start fading out.
        // This prevents a one-frame flash if the singleton carried a partial alpha.
        if (SceneFadeTransition.Instance != null)
        {
            SceneFadeTransition.Instance.SetBlackImmediate();
            StartCoroutine(FadeOutAfterDelay());
        }
        else
        {
            Debug.LogWarning("[GameplaySceneTransitionController] SceneFadeTransition singleton not found. " +
                             "Make sure a GameObject with SceneFadeTransition exists in a persistent/earlier scene.");
        }
    }

    private System.Collections.IEnumerator FadeOutAfterDelay()
    {
        // Small delay so Unity finishes wiring up the scene before we animate
        if (delayBeforeFadeOut > 0f)
            yield return new WaitForSecondsRealtime(delayBeforeFadeOut);

        SceneFadeTransition.Instance.FadeFromBlack(onComplete: () =>
        {
            // Optional: do anything after the fade-out finishes
            // e.g. enable player input, start a countdown, etc.
            Debug.Log("[GameplaySceneTransitionController] Fade-out complete — scene is fully visible.");
        });
    }
}