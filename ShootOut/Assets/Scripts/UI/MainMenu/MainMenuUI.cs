using UnityEngine;
using UnityEngine.UIElements;
using Utils;

[RequireComponent(typeof(UIDocument))]
public sealed class MainMenuUI : GameSystem
{
    private UIDocument document;
    private Button singlePlay;
    private Button multiPlay;

    public override void Init(ResourceManager resources)
    {
        document = GetComponent<UIDocument>();
        document.panelSettings = resources.GetResource<PanelSettings>("MenuPanel");
        document.visualTreeAsset = resources.GetResource<VisualTreeAsset>("MenuLayout");
        document.enabled = true;
        if (isActiveAndEnabled)
        {
            BindButtons();
        }
    }

    private void OnEnable()
    {
        if (document != null)
        {
            BindButtons();
        }
    }

    private void BindButtons()
    {
        singlePlay = UI.FindElement<Button>("SinglePlay", document);
        multiPlay = UI.FindElement<Button>("MultiPlay", document);
        singlePlay.clicked += OpenSinglePlay;
        multiPlay.clicked += OpenMultiPlay;
    }

    private static void OpenSinglePlay()
    {
        Scene.Load(new Scene.SceneData("SinglePlay"));
    }

    private static void OpenMultiPlay()
    {
        Scene.Load(new Scene.SceneData("MultiPlay"));
    }

    private void OnDisable()
    {
        UnbindButtons();
    }

    private void UnbindButtons()
    {
        if (singlePlay != null)
        {
            singlePlay.clicked -= OpenSinglePlay;
            singlePlay = null;
        }
        if (multiPlay != null)
        {
            multiPlay.clicked -= OpenMultiPlay;
            multiPlay = null;
        }
    }

    public override void Shutdown()
    {
        UnbindButtons();
        if (document != null)
        {
            document.enabled = false;
            document.visualTreeAsset = null;
            document.panelSettings = null;
            document = null;
        }
    }
}
