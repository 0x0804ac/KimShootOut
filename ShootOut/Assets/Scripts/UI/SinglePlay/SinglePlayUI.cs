using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public sealed class SinglePlayUI : MonoBehaviour
{
    [SerializeField, Min(0)]
    private int stageCount = 8;

    [SerializeField, Min(0)]
    private int initialStageIndex;

    private readonly StageSelection selection = new StageSelection(0, 0);
    private StageNavigationBar navigation;

    private StageCarousel carousel;

    private void OnEnable()
    {
        bindView();
        registerEvents();

        int previousIndex = selection.GetIndex();
        SetStages(stageCount, previousIndex >= 0 ? previousIndex : initialStageIndex);
    }

    private void OnDisable()
    {
        dispose();
    }
    
    private void bindView()
    {
        var document = GetComponent<UIDocument>();

        navigation = new StageNavigationBar(document);
        carousel = new StageCarousel(Utils.UI.FindElement<VisualElement>("StageViewport", document));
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
    }

    private void showSelection()
    {
        navigation.Show(selection);
        carousel.Show(selection);
    }

    private void dispose()
    {
        navigation.Dispose();
        carousel.Dispose();
        navigation = null;
    }
}
