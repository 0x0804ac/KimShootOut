using UnityEngine;
using UnityEngine.UI;

// Runtime HUD elements share the scene's existing canvas, font and resolution scaling.
internal static class MatchWidgets
{
    internal static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.gameObject.layer = parent.gameObject.layer;
        rect.SetParent(parent, false);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    internal static Image Background(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    internal static Text Label(RectTransform rect, Font font, int size, TextAnchor alignment)
    {
        var label = rect.gameObject.AddComponent<Text>();
        label.raycastTarget = false;
        label.font = font;
        label.fontStyle = FontStyle.Bold;
        label.fontSize = size;
        label.alignment = alignment;
        return label;
    }
}
