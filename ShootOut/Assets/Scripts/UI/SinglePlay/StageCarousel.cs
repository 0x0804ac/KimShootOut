using System;
using UnityEngine;
using UnityEngine.UIElements;

[Serializable]
internal sealed class StageCarousel : IDisposable
{
    private const int ANIMATION_INTERVAL_MS = 16;
    private const int SLOT_COUNT = 5;
    private const float SECONDS_PER_STEP = 0.28f;

    private readonly StageCardView[] cards = new StageCardView[SLOT_COUNT];
    private readonly IVisualElementScheduledItem animation;
    private Texture2D[] stageImages = Array.Empty<Texture2D>();
    private int boundCenterIndex = -1;
    private int count;
    private int target;
    private float position;
    private float start;
    private float duration;
    private double startTime;

    internal StageCarousel(VisualElement viewport, Action<int> clickCard)
    {
        for (int i = 0; i < cards.Length; i++)
        {
            cards[i] = new StageCardView(viewport.Q<TemplateContainer>($"StageSlot{i}"), clickCard);
        }

        animation = viewport.schedule.Execute(animate).Every(ANIMATION_INTERVAL_MS);
        animation.Pause();
    }

    internal void SetImages(Texture2D[] images)
    {
        stageImages = images;
        if (boundCenterIndex >= 0)
        {
            bindCards(boundCenterIndex);
        }
    }

    internal void Show(StageSelection selection, bool animate = true)
    {
        if (!animate || count != selection.GetCount())
        {
            boundCenterIndex = -1;
        }
        count = selection.GetCount();
        target = Math.Max(0, selection.GetIndex());
        if (boundCenterIndex < 0 || position == target)
        {
            animation.Pause();
            render(target);
            return;
        }
        start = position;
        duration = SECONDS_PER_STEP * Mathf.Max(1f, Mathf.Abs(target - start));
        startTime = Time.realtimeSinceStartupAsDouble;
        animation.Resume();
    }

    private void animate()
    {
        float progress = (float)(Time.realtimeSinceStartupAsDouble - startTime) / duration;
        
        render(Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, progress)));

        if (progress >= 1f)
        {
            animation.Pause();
        }
    }

    private void render(float value)
    {
        position = value;
        int center = Mathf.FloorToInt(position + 0.5f);
        
        if (center != boundCenterIndex)
        {
            bindCards(center);
        }

        foreach (var card in cards)
        {
            card.Place(position);
        }
    }

    private void bindCards(int center)
    {
        boundCenterIndex = center;
        int first = Mathf.Max(0, center - cards.Length / 2);
        // Consecutive stages keep their slots until they have left the viewport.
        for (int offset = 0; offset < cards.Length; offset++)
        {
            int index = first + offset;
            int stage = index < count ? index : -1;
            Texture2D image = null;
            if (stage >= 0 && stageImages.Length > 0)
            {
                image = stageImages[Math.Min(stage % 3, stageImages.Length - 1)];
            }
            cards[index % cards.Length].Bind(stage, image);
        }
        cards[center % cards.Length].BringToFront();
    }

    public void Dispose()
    {
        animation.Pause();
        stageImages = Array.Empty<Texture2D>();
        foreach (var card in cards)
        {
            card.Dispose();
        }
    }
}
