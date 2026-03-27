
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class PlayerInteract : MonoBehaviour
{
    [Header("Detection")]
    [SerializeField] private float detectionRadius = 3f; // Bán kính phát hiện 

    private SphereCollider detectionSphere; 
    private readonly HashSet<Iinteractable> nearbyInteractables = new(); // Danh sách các object đang nằm trong vùng 
    private Iinteractable closestInteractable; // Object gần nhất

    private PlayerKick playerKick; 

    private void Awake()
    {
        detectionSphere = GetComponent<SphereCollider>();
        detectionSphere.isTrigger = true; 
        detectionSphere.radius = detectionRadius; 

        playerKick = GetComponent<PlayerKick>();
    }

    public void Tick()
    {
        RefreshClosest(); // Cập nhật object gần nhất mỗi frame
    }

    private void OnTriggerEnter(Collider other)
    {
        // Khi có object đi vào vùng trigger
      
        if (other.TryGetComponent<Iinteractable>(out var interactable))
            nearbyInteractables.Add(interactable);
    }

    private void OnTriggerExit(Collider other)
    {
        // Khi object rời khỏi vùng trigger
        if (other.TryGetComponent<Iinteractable>(out var interactable))
        {
            nearbyInteractables.Remove(interactable); // Xóa khỏi danh sách

            
            if (ReferenceEquals(closestInteractable, interactable))
            {
                closestInteractable = null; // Reset lại
                UIManager.Instance?.ShowKickButton(false); // Ẩn UI
            }
        }
    }

    private void RefreshClosest()
    {
        // Xóa các object null hoặc đã bị destroy khỏi danh sách
        nearbyInteractables.RemoveWhere(i => i == null || (i is MonoBehaviour mb && mb == null));

        // Nếu không có object nào
        if (nearbyInteractables.Count == 0)
        {
            if (closestInteractable != null)
            {
                closestInteractable = null;
                UIManager.Instance?.ShowKickButton(false); // Ẩn UI nếu trước đó có
            }
            return;
        }

        // Tìm object gần nhất
        Iinteractable newClosest = null;
        float minDist = float.MaxValue;

        foreach (var interactable in nearbyInteractables)
        {
            if (interactable is not MonoBehaviour mb) continue;

            // Tính khoảng cách từ player tới object
            float dist = Vector3.Distance(transform.position, mb.transform.position);

            // Nếu gần hơn thì cập nhật
            if (dist < minDist)
            {
                minDist = dist;
                newClosest = interactable;
            }
        }

        // Nếu object gần nhất thay đổi
        if (!ReferenceEquals(newClosest, closestInteractable))
        {
            closestInteractable = newClosest;

            if (closestInteractable != null)
                // Hiện UI với nội dung prompt từ object
                UIManager.Instance?.ShowKickButton(true, closestInteractable.GetPrompt());
            else
                UIManager.Instance?.ShowKickButton(false); // Không có thì ẩn
        }
    }

    public void InteractWithClosest()
    {
        if (closestInteractable is BallController)
            playerKick?.TryKick(); // Gọi logic đá bóng
        else
            closestInteractable?.Interact(); // Gọi tương tác chung
    }

    public Iinteractable GetClosestInteractable() => closestInteractable; // Trả về object gần nhất

}