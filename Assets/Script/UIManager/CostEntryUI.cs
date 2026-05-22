using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CostEntryUI : MonoBehaviour
{
    [SerializeField] Image _icon;
    [SerializeField] TMP_Text _label;

    public void Setup(Sprite sprite, int amount, Color color)
    {
        _icon.sprite = sprite;
        _label.text = amount.ToString();
        _label.color = color;
    }

    public void SetColor(Color color) => _label.color = color;
}