// IInteractable.cs
using UnityEngine;

public interface IInteractable
{
    void Interact(Transform holdPoint);
    void Drop();
}