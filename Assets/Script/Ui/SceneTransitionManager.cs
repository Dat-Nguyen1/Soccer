using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System;

public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    [Header("Transition Settings")]
    [SerializeField] private float transitionDuration = 1f;

    private Image transitionOverlay;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SetupTransitionOverlay();
    }

    private void SetupTransitionOverlay()
    {
        GameObject canvasGO = new GameObject("TransitionCanvas");
        canvasGO.transform.SetParent(transform);

        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;
        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<GraphicRaycaster>();

        GameObject overlayGO = new GameObject("TransitionOverlay");
        overlayGO.transform.SetParent(canvas.transform, false);

        transitionOverlay = overlayGO.AddComponent<Image>();
        transitionOverlay.color = new Color(0f, 0f, 0f, 0f);
        transitionOverlay.raycastTarget = false;

        RectTransform rect = transitionOverlay.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        rect.anchoredPosition = Vector2.zero;
    }

    // Fade to black, then fire onComplete — caller decides what to do
    public void FadeOut(Action onComplete)
    {
        StartCoroutine(Fade(0f, 1f, onComplete));
    }

    // Fade back to clear
    public void FadeIn()
    {
        StartCoroutine(Fade(1f, 0f, null));
    }

    private IEnumerator Fade(float from, float to, Action onComplete)
    {
        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(from, to, elapsed / transitionDuration);
            transitionOverlay.color = new Color(0f, 0f, 0f, alpha);
            yield return null;
        }
        transitionOverlay.color = new Color(0f, 0f, 0f, to);
        onComplete?.Invoke();
    }
}