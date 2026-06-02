// ButtonPunchEffect.cs
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ButtonPunchEffect : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [Header("Press")]
    [SerializeField] private float pressedScale = 0.88f;
    [SerializeField] private float pressDuration = 0.08f;

    [Header("Release Punch")]
    [SerializeField] private Vector3 punchStrength = new Vector3(0.18f, 0.18f, 0f);
    [SerializeField] private float punchDuration = 0.35f;
    [SerializeField] private int punchVibrato = 5;
    [SerializeField] private float punchElasticity = 0.5f;

    private Vector3 _baseScale;

    private void Awake()
    {
        _baseScale = transform.localScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        transform.DOKill();
        transform.DOScale(_baseScale * pressedScale, pressDuration)
                 .SetEase(Ease.OutQuad)
                 .SetUpdate(true); // works even if Time.timeScale = 0
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        transform.DOKill();
        transform.localScale = _baseScale; // reset before punch so it always fires from base
        transform.DOPunchScale(punchStrength, punchDuration, punchVibrato, punchElasticity)
                 .SetUpdate(true);
    }
}