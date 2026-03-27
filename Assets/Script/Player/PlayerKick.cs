// PlayerKick.cs
using UnityEngine;

public class PlayerKick : MonoBehaviour
{
    [Header("Kick Settings")]
    [SerializeField] private float kickSpeed = 15f;         
    [SerializeField] private float arcHeight = 4f;           
    [SerializeField] private float kickDuration = 1.2f;     
    [SerializeField] private float cameraReturnDelay = 2f;   

    private PlayerInteract playerInteract;

    private void Awake()
    {
        playerInteract = GetComponent<PlayerInteract>(); // Lấy component PlayerInteract
    }

    // Đá bóng gần nhất về phía khung thành gần nhất
    public void TryKick()
    {
        if (playerInteract == null) return;

        var interactable = playerInteract.GetClosestInteractable();
        if (interactable is not BallController ball) return;

        ball.KickToNearestGoal(transform.position, kickSpeed, arcHeight, kickDuration, cameraReturnDelay);
    }

    // Tự động đá: tìm bóng xa nhất và đá vào khung thành
    public void TryAutoKick()
    {
        BallController[] balls = FindObjectsOfType<BallController>();
        if (balls.Length == 0) return;

        BallController farthest = null;
        float maxDist = -1f;

        foreach (var ball in balls)
        {
            float d = Vector3.Distance(transform.position, ball.transform.position);
            if (d > maxDist) { maxDist = d; farthest = ball; }
        }

        farthest?.KickToNearestGoal(transform.position, kickSpeed, arcHeight, kickDuration, cameraReturnDelay);
    }
}