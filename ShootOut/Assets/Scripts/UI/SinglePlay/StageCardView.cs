using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UIElements;

[Serializable]
internal sealed class StageCardView
{
    // Translation is relative to the card's own size, so resizing the panel preserves the stack.

    [SerializeField]
    private const float PREVIEW_HEIGHT = 19f;
    [SerializeField]
    private const float PREVIEW_SCALE = 0.78f;

    [SerializeField]
    private const float PREVIEW_X = 69f;
    [SerializeField]
    private const float OUTSIDE_X = 175f;
    private const float HIDDEN_DISTANCE = 1.5f;

    private readonly VisualElement root;
    private readonly VisualElement shade;
    private readonly Label title;
    private Image image;
    
   
    private int index = -1;

    internal StageCardView(TemplateContainer slot)
    {
        root = slot;
        shade = slot.Q<VisualElement>("CardShade");
        title = slot.Q<Label>("CardTitle");
        image = slot.Q<Image>("Image");
    }

    private async void setImage(int stageIndex)
    {
        int i = Mathf.Clamp(stageIndex, 1, 3);
        string address = $"Stage{i}";
        var handle = Addressables.LoadAssetAsync<Texture2D>(address);
        Texture2D tex = await handle.Task;

        if (handle.Status == AsyncOperationStatus.Succeeded)
        {
            image.image = tex;
        }
    }

    internal void Bind(int stageIndex)
    {
        if (index != stageIndex && stageIndex >= 0)
        {
            setImage(stageIndex);
            title.text = $"카드 {stageIndex + 1}";
        }

        index = stageIndex;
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

        // shade.style.opacity = depth;
        image.style.opacity = Mathf.Clamp(1f - depth, 0.5f, 1f);
    }
}
