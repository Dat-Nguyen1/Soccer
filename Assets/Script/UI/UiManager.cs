// UIManager.cs
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; } 

    [Header("Buttons")]
    [SerializeField] private Button kickButton;     // Nút đá bóng
    [SerializeField] private Button autoKickButton; // Nút auto kick
    [SerializeField] private Button resetButton;    // Nút reset scene

    [Header("Optional: Prompt Text")]
    [SerializeField] private TMPro.TextMeshProUGUI promptText; 

    private PlayerKick playerKick;        
    private PlayerInteract playerInteract; 

  
    private void Awake()
    {
        // Đảm bảo chỉ có 1 instance duy nhất 
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        // Tìm player trong scene
        playerKick = FindObjectOfType<PlayerKick>();
        playerInteract = FindObjectOfType<PlayerInteract>();

        // Gán sự kiện cho button
        if (kickButton) kickButton.onClick.AddListener(OnKickClicked);
        if (autoKickButton) autoKickButton.onClick.AddListener(OnAutoKickClicked);
        if (resetButton) resetButton.onClick.AddListener(OnResetClicked);

        ShowKickButton(false); // Ẩn nút kick
    }

  

    // Hiện/ẩn nút kick 
    public void ShowKickButton(bool show, string prompt = "")
    {
        if (kickButton)
            kickButton.gameObject.SetActive(show); 

        if (promptText)
        {
            // Chỉ hiện text nếu có nội dung
            promptText.gameObject.SetActive(show && !string.IsNullOrEmpty(prompt));
            promptText.text = prompt;
        }
    }

    // Bật/tắt khả năng bấm của nút kick
    public void SetKickButtonsInteractable(bool interactable)
    {
        if (kickButton)
            kickButton.interactable = interactable;

        if (autoKickButton)
            autoKickButton.interactable = interactable;
    }

   

  
    private void OnKickClicked()
    {
        playerInteract?.InteractWithClosest();
    }

    //  gọi  PlayerKick
    private void OnAutoKickClicked()
    {
        playerKick?.TryAutoKick();
    }

    //  reload scene hiện tại
    private void OnResetClicked()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        // Spawn lại bóng nếu có hệ thống spawn
        BallSpawner.Instance?.SpawnBall();
    }

    // ── Cleanup ───────────────────────────────────────────────
    private void OnDestroy()
    {
        // Gỡ toàn bộ listener để tránh memory leak
        if (kickButton)
            kickButton.onClick.RemoveListener(OnKickClicked);

        if (autoKickButton)
            autoKickButton.onClick.RemoveListener(OnAutoKickClicked);

        if (resetButton)
            resetButton.onClick.RemoveListener(OnResetClicked);
    }
}