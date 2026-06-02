// LevelSelectionPanel.cs  (only LoadLevel changed — everything else is identical)
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class LevelSelectionPanel : MonoBehaviour
{
    [System.Serializable]
    public class LevelData
    {
        public string displayName;
        public GameObject levelPrefab;
    }

    [Header("Buttons")]
    [SerializeField] private Button backButton;

    [Header("Level Buttons")]
    [SerializeField] private Transform levelButtonContainer;
    [SerializeField] private GameObject levelButtonPrefab;

    [Header("GameScene")]
    [SerializeField] private string levelText;

    [Header("Levels")]
    [SerializeField]
    private LevelData[] levels = new LevelData[]
    {
        new LevelData { displayName = "Level 1" },
        new LevelData { displayName = "Level 2" },
        new LevelData { displayName = "Level 3" },
        new LevelData { displayName = "Level 4" },
        new LevelData { displayName = "Level 5" },
        new LevelData { displayName = "Level 6" },
    };

    private void Awake()
    {
        backButton.onClick.AddListener(OnBackPressed);
    }

    private void OnEnable()
    {
        StartCoroutine(BuildNextFrame());
    }

    private System.Collections.IEnumerator BuildNextFrame()
    {
        yield return null;
        BuildLevelButtons();
    }

    private void BuildLevelButtons()
    {
        foreach (Transform child in levelButtonContainer)
            Destroy(child.gameObject);

        for (int i = 0; i < levels.Length; i++)
        {
            LevelData data = levels[i];
            int index = i;

            bool isLocked;
            if (LevelProgressManager.Instance != null)
            {
                isLocked = !LevelProgressManager.Instance.IsLevelUnlocked(i);
            }
            else
            {
                Debug.LogWarning("[LevelSelectionPanel] LevelProgressManager not found! Defaulting to level 1 only.");
                isLocked = i != 0;
            }

            GameObject btnObj = Instantiate(levelButtonPrefab, levelButtonContainer);
            LevelButton btn = btnObj.GetComponent<LevelButton>();
            if (btn != null)
                btn.Setup(data.displayName, isLocked, () => LoadLevel(index, data.levelPrefab));
        }
    }

    // ✅ NOW: fade to black first, then load the scene once the fade completes
    private void LoadLevel(int index, GameObject levelPrefab)
    {
        LevelLoadRequest.PendingIndex = index;

        if (SceneFadeTransition.Instance != null)
        {
            // Fade to black, then load the scene inside the callback
            SceneFadeTransition.Instance.FadeToBlack(onComplete: () =>
            {
                SceneManager.LoadScene(levelText);
            });
        }
        else
        {
            // No fade singleton found — load immediately as fallback
            Debug.LogWarning("[LevelSelectionPanel] SceneFadeTransition not found. Loading scene without fade.");
            SceneManager.LoadScene(levelText);
        }
    }

    private void OnBackPressed()
    {
        PanelMenuController.Instance.SlideToMainMenu();
    }
}