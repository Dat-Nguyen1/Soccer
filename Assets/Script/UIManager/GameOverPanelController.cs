using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class GameOverPanelController : MonoBehaviour
{
    [Header("Stats Labels")]
    [SerializeField] TMP_Text _killsValueText;
    [SerializeField] TMP_Text _timeValueText;

    [Header("Button")]
    [SerializeField] Button _mainMenuButton;

    [Header("Animation Settings")]
    [SerializeField] RectTransform _contentContainer;
    [SerializeField] CanvasGroup _canvasGroup;
    [SerializeField] float _punchStrength = 0.35f;
    [SerializeField] float _punchDuration = 0.55f;
    [SerializeField] int _punchVibrato = 1;
    [SerializeField] float _punchElasticity = 0.4f;
    [SerializeField] float _fadeDuration = 0.2f;

    void Awake()
    {
        if (_mainMenuButton != null)
            _mainMenuButton.onClick.AddListener(OnMainMenuClicked);

        // Hide the root GameObject itself
        gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (_mainMenuButton != null)
            _mainMenuButton.onClick.RemoveListener(OnMainMenuClicked);
    }

    public void Show(int killCount, float survivalSeconds)
    {
        // ── Populate stats ────────────────────────────────────────────────────
        if (_killsValueText != null)
            _killsValueText.text = killCount.ToString();

        if (_timeValueText != null)
        {
            int total = Mathf.FloorToInt(survivalSeconds);
            _timeValueText.text = $"{total / 60:00}:{total % 60:00}";
        }

        // ── Reset state BEFORE activating so DOTween starts from zero ─────────
        if (_contentContainer != null)
        {
            DOTween.Kill(_contentContainer);
            _contentContainer.localScale = Vector3.zero;
        }

        if (_canvasGroup != null)
        {
            DOTween.Kill(_canvasGroup);
            _canvasGroup.alpha = 0f;
        }

        // ── Now activate, then animate on the next frame ───────────────────────
        gameObject.SetActive(true);
        StartCoroutine(AnimateNextFrame());
    }

    System.Collections.IEnumerator AnimateNextFrame()
    {
        // Wait one real-time frame so Unity finishes the activation layout pass
        yield return null;
        PlayEntranceAnimation();
    }
    public void Hide()
    {
        if (_contentContainer != null) DOTween.Kill(_contentContainer);
        if (_canvasGroup != null) DOTween.Kill(_canvasGroup);
        gameObject.SetActive(false);
    }

    void PlayEntranceAnimation()
    {
        if (_contentContainer == null) return;

        if (_canvasGroup != null && _fadeDuration > 0f)
        {
            _canvasGroup.DOFade(1f, _fadeDuration)
                .SetEase(Ease.OutQuad)
                .SetUpdate(true);
        }

        _contentContainer
            .DOScale(Vector3.one, _punchDuration * 0.5f)
            .SetEase(Ease.OutBack)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                _contentContainer
                    .DOPunchScale(Vector3.one * _punchStrength, _punchDuration * 0.5f, _punchVibrato, _punchElasticity)
                    .SetUpdate(true);
            });
    }

    void OnMainMenuClicked()
    {
        Time.timeScale = 1f;

        if (_contentContainer != null)
        {
            DOTween.Kill(_contentContainer);
            _contentContainer
                .DOScale(Vector3.one * 0.9f, 0.08f)
                .SetUpdate(true)
                .OnComplete(() => GameManager.Instance?.QuitToMainMenu());
        }
        else
        {
            GameManager.Instance?.QuitToMainMenu();
        }
    }
}