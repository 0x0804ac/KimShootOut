using System;
using UnityEngine;
using UnityEngine.UIElements;

[Serializable]
internal sealed class StageCardView : IDisposable
{
    private const float PREVIEW_HEIGHT = 19f;
    private const float PREVIEW_SCALE = 0.78f;
    private const float PREVIEW_X = 69f;
    private const float OUTSIDE_X = 175f;
    private const float HIDDEN_DISTANCE = 1.5f;

    private readonly VisualElement root;
    private readonly Label title;
    private readonly Image image;
    private readonly Action<int> clickCard;
    private int index = -1;

    internal StageCardView(TemplateContainer slot, Action<int> clickCard)
    {
        root = slot;
        title = slot.Q<Label>("CardTitle");
        image = slot.Q<Image>("Image");
        this.clickCard = clickCard;
        root.RegisterCallback<ClickEvent>(onClick);
    }

    private void onClick(ClickEvent evt)
    {
        if (evt.button == 0 && index >= 0)
        {
            clickCard(index);
        }
    }

    internal void Bind(int stageIndex, Texture2D texture)
    {
        if (index != stageIndex)
        {
            index = stageIndex;
            title.text = index >= 0 ? $"카드 {index + 1}" : string.Empty;
        }
        if (image != null)
        {
            image.image = texture;
        }
    }

    public void Dispose()
    {
        root.UnregisterCallback<ClickEvent>(onClick);
        Bind(-1, null);
    }

    internal void BringToFront()
    {
        root.BringToFront();
    }

    internal void Place(float position)
    {
        float offset = index - position;
        float distance = Mathf.Abs(offset);

        bool visible = index >= 0 && distance < HIDDEN_DISTANCE;
        root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        if (!visible)
        {
            return;
        }

        float depth = Mathf.Clamp01(distance);
        float scale = Mathf.Lerp(1f, PREVIEW_SCALE, depth);
        
        float outsideProgress = Mathf.InverseLerp(1f, HIDDEN_DISTANCE, distance);
        float x = Mathf.Sign(offset) * Mathf.Lerp(PREVIEW_X * depth, OUTSIDE_X, outsideProgress);

        root.style.translate = new Translate(Length.Percent(x), Length.Percent(PREVIEW_HEIGHT * depth));
        root.style.scale = new Scale(new Vector3(scale, scale, 1f));
        root.style.opacity = 1f - outsideProgress;

        if (image != null)
        {
            image.style.opacity = Mathf.Clamp(1f - depth, 0.5f, 1f);
        }
    }
}
