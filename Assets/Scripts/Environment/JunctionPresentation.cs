using UnityEngine;

public sealed class JunctionPresentation : MonoBehaviour
{
    [SerializeField] private SpriteRenderer[] leftPassage;
    [SerializeField] private SpriteRenderer[] rightPassage;
    [SerializeField] private Color leftColor = new Color(0.42f, 0.67f, 0.68f);
    [SerializeField] private Color rightColor = new Color(0.40f, 0.60f, 0.69f);
    [SerializeField] private Color selectedColor = new Color(0.72f, 0.98f, 0.91f);

    internal void Show()
    {
        SetSelection(-1);
        gameObject.SetActive(true);
    }

    internal void Hide()
    {
        SetSelection(-1);
        gameObject.SetActive(false);
    }

    internal void SetSelection(int index)
    {
        Tint(leftPassage, index == 0 ? selectedColor : leftColor);
        Tint(rightPassage, index == 1 ? selectedColor : rightColor);
    }

    private static void Tint(SpriteRenderer[] passage, Color color)
    {
        foreach (var sprite in passage)
            if (sprite != null)
                sprite.color = color;
    }
}
