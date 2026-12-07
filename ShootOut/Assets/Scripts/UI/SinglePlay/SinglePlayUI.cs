using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Utils;

[RequireComponent(typeof(UIDocument))]
public sealed class SinglePlayUI : MonoBehaviour
{
    private const string STAGE_IMAGE_GROUP = "StageCards";

    [SerializeField, Min(0)]
    private int stageCount = 8;

    [SerializeField, Min(0)]
    private int initialStageIndex;

    [SerializeField]
    private TextAsset stageCardMetadata;

    private readonly StageSelection selection = new StageSelection(0, 0);
    private readonly List<ResourceLease<Texture2D>> imageLeases = new();
    private StageNavigationBar navigation;
    private StageCarousel carousel;
    private VisualElement root;
    private bool loading;
    private CancellationTokenSource imageLoading;

    private void OnEnable()
    {
        loading = false;
        bindView();
        registerEvents();

        int previousIndex = selection.GetIndex();
        SetStages(stageCount, previousIndex >= 0 ? previousIndex : initialStageIndex);
        imageLoading = new CancellationTokenSource();
        _ = loadStageImagesAsync(carousel, imageLoading.Token);
    }

    private void OnDisable()
    {
        dispose();
    }

    private void bindView()
    {
        var document = GetComponent<UIDocument>();

        root = document.rootVisualElement;
        navigation = new StageNavigationBar(document);
        carousel = new StageCarousel(UI.FindElement<VisualElement>("StageViewport", document), clickCard);
    }

    private async Task loadStageImagesAsync(StageCarousel view, CancellationToken cancellation)
    {
        if (stageCardMetadata == null)
        {
            return;
        }

        try
        {
            ResourceManager manager = ResourceManager.GetInstance();
            await manager.UseCatalogAsync(stageCardMetadata, cancellation);
            cancellation.ThrowIfCancellationRequested();
            var rows = manager.GetGroupResources(STAGE_IMAGE_GROUP);
            var images = new Texture2D[rows.Count];
            for (int i = 0; i < rows.Count; i++)
            {
                var lease = await manager.AcquireResourceAsync<Texture2D>(STAGE_IMAGE_GROUP, rows[i].key);
                if (carousel != view)
                {
                    lease.Dispose();
                    return;
                }
                imageLeases.Add(lease);
                images[i] = lease.GetValue();
            }
            view.SetImages(images);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            if (carousel == view)
            {
                releaseStageImages();
                UnityEngine.Debug.LogException(error, this);
            }
        }
    }

    private void releaseStageImages()
    {
        foreach (var lease in imageLeases)
        {
            lease.Dispose();
        }
        imageLeases.Clear();
    }

    public void SetStages(int count, int selectedIndex)
    {
        selection.Reset(count, selectedIndex);
        stageCount = selection.GetCount();
        if (navigation == null)
        {
            return;
        }

        navigation.Show(selection);
        carousel.Show(selection, animate: false);
    }

    private void registerEvents()
    {
        selection.RegiesterChangedAction(showSelection);
        navigation.RegisterEvents(selection.Move);
        root.RegisterCallback<NavigationSubmitEvent>(onSubmit, TrickleDown.TrickleDown);
    }

    private static bool enterPressed()
    {
        var keyboard = Keyboard.current;
        return keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame);
    }

    private void Update()
    {
        // Enter also works before a navigation button has keyboard focus.
        if (enterPressed())
        {
            startSelectedStage();
        }
    }

    private void onSubmit(NavigationSubmitEvent evt)
    {
        if (enterPressed())
        {
            evt.StopPropagation();
            startSelectedStage();
        }
    }

    private void clickCard(int stageIndex)
    {
        if (stageIndex == selection.GetIndex())
        {
            startSelectedStage();
        }
        else if (!loading)
        {
            selection.Move(stageIndex < selection.GetIndex() ? -1 : 1);
        }
    }

    private void startSelectedStage()
    {
        if (loading || selection.GetIndex() < 0)
        {
            return;
        }

        loading = true;
        GameSetting.SelectSinglePlayStage(selection.GetIndex());
        root.SetEnabled(false);
        Scene.Load(new Scene.SceneData("Test"));
    }

    private void showSelection()
    {
        navigation.Show(selection);
        carousel.Show(selection);
    }

    private void dispose()
    {
        imageLoading.Cancel();
        imageLoading.Dispose();
        imageLoading = null;
        selection.UnregisterChangedAction(showSelection);
        root.UnregisterCallback<NavigationSubmitEvent>(onSubmit, TrickleDown.TrickleDown);
        root.SetEnabled(true);
        navigation.Dispose();
        carousel.Dispose();
        carousel = null;
        releaseStageImages();
        navigation = null;
    }
}
