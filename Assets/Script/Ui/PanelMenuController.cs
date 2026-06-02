using UnityEngine;
using System.Collections;

public class PanelMenuController : MonoBehaviour
{
    public static PanelMenuController Instance { get; private set; }

    [Header("Panels")]
    [SerializeField] private RectTransform mainMenuPanel;
    [SerializeField] private RectTransform levelSelectionPanel;

    [Header("Slide Settings")]
    [SerializeField] private float slideDuration = 0.5f;

    private float screenWidth;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        screenWidth = Screen.width;
        levelSelectionPanel.anchoredPosition = new Vector2(screenWidth, 0);
    }

    public void SlideToLevelSelection()
    {
        StartCoroutine(SlidePanels(mainMenuPanel, levelSelectionPanel));
    }

    public void SlideToMainMenu()
    {
        StartCoroutine(SlidePanels(levelSelectionPanel, mainMenuPanel, reverse: true));
    }

    private IEnumerator SlidePanels(RectTransform from, RectTransform to, bool reverse = false)
    {
        float elapsed = 0f;

        Vector2 fromEnd = new Vector2(reverse ? screenWidth : -screenWidth, 0);
        Vector2 toEnd = Vector2.zero;

        Vector2 fromStart = from.anchoredPosition;
        Vector2 toStart = to.anchoredPosition;

        while (elapsed < slideDuration)
        {
            elapsed += Time.deltaTime;
            float smooth = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / slideDuration));

            from.anchoredPosition = Vector2.Lerp(fromStart, fromEnd, smooth);
            to.anchoredPosition = Vector2.Lerp(toStart, toEnd, smooth);

            yield return null;
        }

        from.anchoredPosition = fromEnd;
        to.anchoredPosition = toEnd;
    }
}