using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class StartMenuPanel : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button quitButton;

  
   
    private void Awake()
    {
        playButton.onClick.AddListener(OnPlayPressed);
        resumeButton.onClick.AddListener(OnResumePressed);
        quitButton.onClick.AddListener(OnQuitPressed);
    }

    private void OnPlayPressed()
    {
        PanelMenuController.Instance.SlideToLevelSelection();
    }

    private void OnResumePressed()
    {
        // TODO: implement resume logic
    }

    private void OnQuitPressed()
    {
        // TODO: implement quit logic
    }
}