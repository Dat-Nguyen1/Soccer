// Freezable.cs
using UnityEngine;

public class Freezable : MonoBehaviour
{
    private Rigidbody2D rb;
    private Vector2 savedVelocity;
    private float savedAngularVelocity;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        TimeStopController.OnFreezeToggled += OnFreezeToggled;
    }

    private void OnDisable()
    {
        TimeStopController.OnFreezeToggled -= OnFreezeToggled;
    }

    private void OnFreezeToggled(bool isFrozen)
    {
        if (rb == null) return;

        if (isFrozen)
        {
            savedVelocity = rb.linearVelocity;
            savedAngularVelocity = rb.angularVelocity;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }
        else
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.linearVelocity = savedVelocity;
            rb.angularVelocity = savedAngularVelocity;
        }
    }
}