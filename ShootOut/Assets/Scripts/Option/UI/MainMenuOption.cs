using UnityEngine;
using UnityEngine.UIElements;

namespace ShootOut.Option
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    [RequireComponent(typeof(LanguageOptionPanel), typeof(VideoOptionPanel), typeof(AudioOptionPanel))]
    [RequireComponent(typeof(ControlOptionPanel), typeof(ApplyButton), typeof(CancelButton))]
    public class MainMenuOption : MonoBehaviour
    {
        private const string CONTENT_PANEL = "content-panel";
        private const string TOP_PANEL = "top-panel";
        private const string OPTION_PANEL = "option-panel";
        private const string CONTROL_LIST = "control-list";

        private VisualElement panel;
        private ScrollView optionPanel;
        private Button menuButton;
        private ApplyButton apply;
        private CancelButton cancel;
        private OptionView[] views;

        private void OnEnable()
        {
            initializeControls();
            menuButton.clicked += returnToMenu;
            Show();
        }

        private void OnDisable()
        {
            if (panel == null)
            {
                return;
            }

            menuButton.clicked -= returnToMenu;
            panel = null;
        }

        public void Show()
        {
            OptionService service = OptionManager.GetInstance().GetService();
            if (service.IsInitialized())
            {
                OptionDraft draft = service.CreateDraft();
                foreach (OptionView view in views)
                {
                    view.Bind(draft);
                }
            }

            apply.enabled = true;
            cancel.enabled = true;
        }

        private void returnToMenu()
        {
            Debug.Log("변경 사항을 적용하지 않고 취소한다. 메인 메뉴 씬으로 이동한다.");
        }

        private void initializeControls()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            panel = root.Q(CONTENT_PANEL);
            VisualElement top = panel.Q(TOP_PANEL);
            menuButton = top.Q<Button>();

            VisualElement optionPanelParent = panel.Q(OPTION_PANEL);
            optionPanel = optionPanelParent.Q<ScrollView>();
            ScrollView controlList = optionPanel.Q<ScrollView>(CONTROL_LIST);
            controlList.style.maxHeight = StyleKeyword.None;
            controlList.nestedInteractionKind =
                ScrollView.NestedInteractionKind.ForwardScrolling;

            apply = GetComponent<ApplyButton>();
            cancel = GetComponent<CancelButton>();
            views = GetComponents<OptionView>();
        }
    }
}
