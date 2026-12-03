using System;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
internal sealed class ChoiceCardStyle
{
    [SerializeField] private Sprite normal;
    [SerializeField] private Sprite selected;
    [SerializeField] private Sprite unavailable;

    internal void Apply(Button button, bool isSelected, bool isAvailable = true)
    {
        // Button transitions target a separate hover layer. This image represents the logical choice.
        var background = button.GetComponent<Image>();
        background.sprite = !isAvailable ? unavailable : isSelected ? selected : normal;
    }
}
