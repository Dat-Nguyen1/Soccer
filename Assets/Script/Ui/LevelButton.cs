using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

// Attach this to your level button prefab
public class LevelButton : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private TextMeshProUGUI labelText;
    [SerializeField] private GameObject lockIcon;

    public void Setup(string displayName, bool isLocked, Action onClickAction)
    {
        labelText.text = displayName;

        if (lockIcon != null)
            lockIcon.SetActive(isLocked);

        button.interactable = !isLocked;

        if (!isLocked)
            button.onClick.AddListener(() => onClickAction());
    }
}