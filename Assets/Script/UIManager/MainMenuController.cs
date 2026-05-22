// MainMenuController.cs
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class MainMenuController : MonoBehaviour
{
    [Header("Nav Buttons")]
    [SerializeField] private Button loadoutButton;
    [SerializeField] private Button battleButton;
    [SerializeField] private Button shopButton;

    [Header("Panels")]
    [SerializeField] private GameObject loadoutPanel;
    [SerializeField] private GameObject battlePanel;
    [SerializeField] private GameObject shopPanel;

    [Header("Slide Settings")]
    [SerializeField] private float slideSpeed = 10f;

    [Header("Music")]
    [SerializeField] private MusicDefinition mainMenuMusicDef;
    [SerializeField] private MusicDefinition battleMusicDef;

    [Header("Play Button & Transition")]
    [SerializeField] private Button playButton;

    [Tooltip("Must match the exact scene name in File > Build Profiles. " +
             "This is the GameManager scene, NOT a map/level scene.")]
    [SerializeField] private string gameManagerSceneName = "GameManager";

    [SerializeField] private float musicToTransitionDelay = 0.15f;

    private RectTransform loadoutRT, battleRT, shopRT;
    private int currentIndex = 1;
    private float panelWidth;
    private Coroutine slideCoroutine;
    private bool _transitioning;

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    private void Start()
    {
        loadoutRT = loadoutPanel.GetComponent<RectTransform>();
        battleRT = battlePanel.GetComponent<RectTransform>();
        shopRT = shopPanel.GetComponent<RectTransform>();

        loadoutPanel.SetActive(true);
        battlePanel.SetActive(true);
        shopPanel.SetActive(true);

        shopButton.onClick.AddListener(() => SlideTo(0));
        battleButton.onClick.AddListener(() => SlideTo(1));
        loadoutButton.onClick.AddListener(() => SlideTo(2));

        if (playButton != null)
            playButton.onClick.AddListener(OnPlayPressed);

        if (mainMenuMusicDef != null)
            MusicManager.Play(mainMenuMusicDef);

        // Delay Reveal until Canvas has fully laid out and panelWidth is valid.
        StartCoroutine(RevealWhenReady());
    }

    // ── Delayed reveal ────────────────────────────────────────────────────────

    private IEnumerator RevealWhenReady()
    {
        yield return new WaitForEndOfFrame();
        Canvas.ForceUpdateCanvases();

        panelWidth = battleRT.rect.width;

        while (panelWidth <= 0f)
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            panelWidth = battleRT.rect.width;
        }

        SetPanelX(shopRT, -panelWidth);
        SetPanelX(battleRT, 0f);
        SetPanelX(loadoutRT, panelWidth);

        SceneTransitionManager.Instance?.Reveal();
    }

    // ── Play button ───────────────────────────────────────────────────────────

    private void OnPlayPressed()
    {
        if (_transitioning) return;
        _transitioning = true;
        if (playButton != null) playButton.interactable = false;
        StartCoroutine(TransitionToGame());
    }

    private IEnumerator TransitionToGame()
    {
        if (battleMusicDef != null)
            MusicManager.Play(battleMusicDef);

        yield return new WaitForSeconds(musicToTransitionDelay);

        // GameManager is a plain build-settings scene — use LoadScene(), not Addressable.
        // Map/level scenes are loaded additively by GameManagerBootstrapper via PendingMapLoader.
        // GameManagerBootstrapper.BeginPlayWhenReady() calls Reveal().
        SceneTransitionManager.Instance.LoadScene(gameManagerSceneName);
    }

    // ── Panel slide ───────────────────────────────────────────────────────────

    private void SlideTo(int targetIndex)
    {
        if (targetIndex == currentIndex) return;
        if (slideCoroutine != null) StopCoroutine(slideCoroutine);
        slideCoroutine = StartCoroutine(SlideCoroutine(targetIndex));
        currentIndex = targetIndex;
    }

    private IEnumerator SlideCoroutine(int targetIndex)
    {
        float shopTarget = (0 - targetIndex) * panelWidth;
        float battleTarget = (1 - targetIndex) * panelWidth;
        float loadoutTarget = (2 - targetIndex) * panelWidth;

        while (true)
        {
            float dt = Time.deltaTime * slideSpeed;

            float newShop = Mathf.Lerp(shopRT.anchoredPosition.x, shopTarget, dt);
            float newBattle = Mathf.Lerp(battleRT.anchoredPosition.x, battleTarget, dt);
            float newLoadout = Mathf.Lerp(loadoutRT.anchoredPosition.x, loadoutTarget, dt);

            SetPanelX(shopRT, newShop);
            SetPanelX(battleRT, newBattle);
            SetPanelX(loadoutRT, newLoadout);

            bool done = Mathf.Abs(newShop - shopTarget) < 0.5f &&
                        Mathf.Abs(newBattle - battleTarget) < 0.5f &&
                        Mathf.Abs(newLoadout - loadoutTarget) < 0.5f;

            if (done)
            {
                SetPanelX(shopRT, shopTarget);
                SetPanelX(battleRT, battleTarget);
                SetPanelX(loadoutRT, loadoutTarget);
                yield break;
            }

            yield return null;
        }
    }

    private void SetPanelX(RectTransform rt, float x) =>
        rt.anchoredPosition = new Vector2(x, rt.anchoredPosition.y);
}