// CameraController.cs
using System.Collections;
using UnityEngine;
using Cinemachine;

public class CameraController : MonoBehaviour
{
    public static CameraController Instance { get; private set; } 

    [Header("Virtual Cameras")]
    [SerializeField] private CinemachineVirtualCamera vcamPlayer; // Camera theo player
    [SerializeField] private CinemachineVirtualCamera vcamBall;   // Camera theo bóng

    [Header("Priorities")]
    [SerializeField] private int idlePriority = 10;   // Priority khi camera không active
    [SerializeField] private int activePriority = 20; // Priority khi camera đang active

    [Header("Timing")]
    [SerializeField] private float returnDelay = 2f; // Thời gian delay trước khi quay lại player

    private Coroutine _returnRoutine; 

    private void Awake()
    {
        
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        
        if (vcamPlayer == null)
            Debug.LogError("CameraController: vcamPlayer chưa được gán!");

        if (vcamBall == null)
            Debug.LogError("CameraController: vcamBall chưa được gán!");

        
        if (FindObjectOfType<CinemachineBrain>() == null)
            Debug.LogError("CameraController: Không tìm thấy CinemachineBrain trên camera!");

        ForcePlayerCam(); // Bắt đầu với camera player
    }

  

    // Gọi khi muốn camera theo bóng
    public void FollowBall(Transform ball)
    {
        if (vcamBall == null)
        {
            Debug.LogError("CameraController: vcamBall bị null!");
            return;
        }

       
        if (_returnRoutine != null)
        {
            StopCoroutine(_returnRoutine);
            _returnRoutine = null;
        }

        // Gán target follow và lookAt cho camera bóng
        vcamBall.Follow = ball;
        vcamBall.LookAt = ball;

        // Set priority để chuyển camera
        vcamBall.Priority = activePriority;
        vcamPlayer.Priority = idlePriority;

        Debug.Log($"[Cam] FollowBall → vcamBall priority={vcamBall.Priority}, vcamPlayer priority={vcamPlayer.Priority}");
    }

   
    public void ReturnToPlayer()
    {
        Debug.Log("[Cam] ReturnToPlayer được gọi — bắt đầu đếm thời gian");

        
        if (_returnRoutine != null)
            StopCoroutine(_returnRoutine);

        _returnRoutine = StartCoroutine(DelayedReturn());
    }


    // Coroutine delay trước khi chuyển về player
    private IEnumerator DelayedReturn()
    {
        Debug.Log($"[Cam] Đợi {returnDelay} giây trước khi quay về player...");

        yield return new WaitForSeconds(returnDelay);

        ForcePlayerCam(); // Chuyển về camera player
        _returnRoutine = null;

        Debug.Log("[Cam] Đã quay lại camera player");
    }

   
    private void ForcePlayerCam()
    {
        if (vcamBall != null)
            vcamBall.Priority = idlePriority; // Tắt camera bóng

        if (vcamPlayer != null)
            vcamPlayer.Priority = activePriority; // Bật camera player
    }
}