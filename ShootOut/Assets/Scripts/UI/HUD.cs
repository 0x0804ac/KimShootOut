using UnityEngine;
using UnityEngine.UIElements;
using ShootOut.Game;
using ShootOut.Core;
using ShootOut.Core.Input;
using ShootOut.UI;


public class HUD : MonoBehaviour
{
    private UIDocument document;

    private VisualElement augmentViewport;
    private VisualElement inventoryViewport;

    private AugmentSelection augmentSelection;
    private Invetory inventory;

    private GameInput.UIActions uiActions;

    private bool isActive = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        document = GetComponent<UIDocument>();

        createAugmentSelection(document);
        createInventory(document);

        uiActions = InputManager.GetInstance().GetMap<GameInput.UIActions>();
    }

    // Update is called once per frame
    void Update()
    {
        if(uiActions.AugmentSelection.WasPressedThisFrame())
        {
            isActive = !isActive;
            augmentViewport.style.display = isActive ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }

    private void createAugmentSelection(UIDocument document)
    {
        augmentViewport = UI.FindElement<VisualElement>("AugmentViewport", document);
        augmentSelection = new AugmentSelection(augmentViewport);
    }

    private void createInventory(UIDocument document)
    {
        inventoryViewport = UI.FindElement<VisualElement>("InventoryViewport", document);
        inventory = new Invetory(inventoryViewport);
    }
}
