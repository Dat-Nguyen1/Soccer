using UnityEngine;
using UnityEngine.InputSystem;
using System;
using System.Collections;

public class TimeStopController : MonoBehaviour
{
    public static TimeStopController Instance { get; private set; }
    public bool IsFrozen { get; private set; }

    public static event Action<bool> OnFreezeToggled;

    [Header("Fullscreen Shader")]
    [SerializeField] private Material fullscreenMaterial;
    [SerializeField] private string vignettePropertyName = "_VignetteIntensity";

    [Header("Vignette Settings")]
    [SerializeField] private float vignetteIntensityFrozen = 1.5f;
    [SerializeField] private float vignetteFadeInDuration = 0.25f;
    [SerializeField] private float vignetteFadeOutDuration = 0.5f; // slower fade out

    private Coroutine vignetteCoroutine;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
    }

    private void Start()
    {
        ForceResume();
        if (fullscreenMaterial == null)
            Debug.LogWarning("[TimeStopController] No fullscreen material assigned!");
        else
            fullscreenMaterial.SetFloat(vignettePropertyName, 0f);
    }

    public void ToggleTimeStop()
    {
        IsFrozen = !IsFrozen;
        OnFreezeToggled?.Invoke(IsFrozen);

        if (fullscreenMaterial != null)
        {
            if (vignetteCoroutine != null) StopCoroutine(vignetteCoroutine);

            vignetteCoroutine = IsFrozen
                ? StartCoroutine(FadeVignette(vignetteIntensityFrozen, vignetteFadeInDuration))
                : StartCoroutine(FadeVignette(0f, vignetteFadeOutDuration)); // slow fade out
        }

        Debug.Log($"[TimeStopController] Time {(IsFrozen ? "FROZEN" : "RESUMED")}");
    }

    private IEnumerator FadeVignette(float targetIntensity, float duration)
    {
        float start = fullscreenMaterial.GetFloat(vignettePropertyName);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            fullscreenMaterial.SetFloat(vignettePropertyName,
                Mathf.Lerp(start, targetIntensity, elapsed / duration));
            yield return null;
        }

        fullscreenMaterial.SetFloat(vignettePropertyName, targetIntensity);
    }
    public void ForceResume()
    {
        if (!IsFrozen)
            return;

        IsFrozen = false;
        OnFreezeToggled?.Invoke(false);

        if (fullscreenMaterial != null)
        {
            if (vignetteCoroutine != null)
                StopCoroutine(vignetteCoroutine);

            vignetteCoroutine =
                StartCoroutine(FadeVignette(0f, vignetteFadeOutDuration));
        }
    }
    private void OnDestroy()
    {
        if (Instance == this)
        {
            if (vignetteCoroutine != null) StopCoroutine(vignetteCoroutine);
            if (fullscreenMaterial != null)
                fullscreenMaterial.SetFloat(vignettePropertyName, 0f);
        }
    }
}