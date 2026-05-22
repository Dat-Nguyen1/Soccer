// StartMenuController.cs
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class StartMenuController : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private RectTransform titleTransform;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private Button playButton;

    [Header("Music")]
    [SerializeField] private MusicDefinition startMusicDef;

    [Header("Scene")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Title Animation")]
    [SerializeField] private float bobHeight = 18f;
    [SerializeField] private float bobSpeed = 1.2f;
    [SerializeField] private float scaleMin = 0.95f;
    [SerializeField] private float scaleMax = 1.05f;
    [SerializeField] private float pulseSpeed = 0.9f;

    [Header("Title Rotation")]
    [SerializeField] private float rotAngle = 60f;
    [SerializeField] private float rotSpeed = 0.5f;

    private Vector2 _titleOrigin;
    private bool _transitioning;

    private void Start()
    {
        // Scene is ready — slide the transition panel away.
        SceneTransitionManager.Instance?.Reveal();

        _titleOrigin = titleTransform.anchoredPosition;

        if (startMusicDef != null)
            MusicManager.Play(startMusicDef);

        playButton.onClick.AddListener(OnPlayPressed);
        StartCoroutine(AnimateTitle());
    }

    private void OnPlayPressed()
    {
        if (_transitioning) return;
        _transitioning = true;
        playButton.interactable = false;

        // MainMenu is a plain build-settings scene — use LoadScene(), not Addressable.
        // MainMenuController.RevealWhenReady() calls Reveal().
        SceneTransitionManager.Instance.LoadScene(mainMenuSceneName);
    }

    private IEnumerator AnimateTitle()
    {
        float t = 0f;
        while (true)
        {
            t += Time.deltaTime;

            float bobOffset = Mathf.Sin(t * bobSpeed * Mathf.PI * 2f) * bobHeight;
            titleTransform.anchoredPosition =
                new Vector2(_titleOrigin.x, _titleOrigin.y + bobOffset);

            float scale = Mathf.Lerp(scaleMin, scaleMax,
                (Mathf.Cos(t * pulseSpeed * Mathf.PI * 2f) + 1f) * 0.5f);
            titleTransform.localScale = Vector3.one * scale;

            float zRot = Mathf.Sin(t * rotSpeed * Mathf.PI * 2f) * rotAngle;
            titleTransform.localRotation = Quaternion.Euler(0f, 0f, zRot);

            yield return null;
        }
    }
}