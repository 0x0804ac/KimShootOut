using UnityEngine;
using UnityEngine.UIElements;

namespace ShootOut.Option
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    [RequireComponent(typeof(LanguageOptionPanel), typeof(VideoOptionPanel), typeof(AudioOptionPanel))]
    [RequireComponent(typeof(ControlOptionPanel), typeof(ApplyButton), typeof(CancelButton))]
    public sealed class OptionMenu : MonoBehaviour
    {
        private enum EWindowType
        {
            MainMenu,
            InGame
        }

        [SerializeField] private EWindowType windowType;

        [Header("인게임 옵션 카테고리")]
        [SerializeField] private bool showLanguage;
        [SerializeField] private bool showVideo = true;
        [SerializeField] private bool showAudio = true;
        [SerializeField] private bool showControls;

        private VisualElement window;
        private ScrollView optionPanel;
        private Button openButton;
        private Button closeButton;
        private ApplyButton apply;
        private CancelButton cancel;
        private OptionView[] views;
        private bool isOpen;

        private void OnValidate()
        {
            ensureVisibleSection();
        }

        private void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            window = root.Q("option-window");
            if (window == null)
            {
                Debug.LogError("OptionMenu.uxml에서 옵션 창을 찾을 수 없습니다.", this);
                return;
            }

            optionPanel = window.Q<ScrollView>("option-panel");
            ScrollView controlList = optionPanel.Q<ScrollView>("control-list");
            controlList.style.maxHeight = StyleKeyword.None;
            controlList.nestedInteractionKind =
                ScrollView.NestedInteractionKind.ForwardScrolling;

            openButton = root.Q<Button>("open-options");
            closeButton = window.Q<Button>("close-options");
            apply = GetComponent<ApplyButton>();
            cancel = GetComponent<CancelButton>();
            views = GetComponents<OptionView>();

            bool inGame = windowType == EWindowType.InGame;
            window.EnableInClassList("in-game", inGame);
            if (inGame)
            {
                openButton.clicked += Show;
                closeButton.clicked += Hide;
                apply.Executed += Hide;
                cancel.Executed += Hide;
                Hide();
            }
            else
            {
                Show();
            }
        }

        private void OnDisable()
        {
            if (window == null)
            {
                return;
            }

            openButton.clicked -= Show;
            closeButton.clicked -= Hide;
            apply.Executed -= Hide;
            cancel.Executed -= Hide;
            Hide();
            openButton.style.display = DisplayStyle.None;
            window = null;
        }

        public void Show()
        {
            if (window == null || isOpen)
            {
                return;
            }
            /*
            참고로 OnEnable()은 GameObject 또는 MonoBehaviour가 활성화될 때 호출됩니다.
            VisualElement의 display 속성만 변경하여 화면을 표시하는 구조라면
            별도의 Show() 메서드에서 초기화를 시작해야 합니다.
            */
            ensureVisibleSection();
            isOpen = true;
            openButton.style.display = DisplayStyle.None;
            window.style.display = DisplayStyle.Flex;
            optionPanel.scrollOffset = Vector2.zero;

            // 닫혀 있는 동안 다른 창에서 변경한 옵션도 새 임시본에 반영한다.
            // 최초 초기화가 진행 중이면 OptionView들이 완료 후 임시본 하나를 공유한다.
            OptionService service = OptionManager.GetInstance().GetService();
            if (service.IsInitialized())
            {
                OptionDraft draft = service.CreateDraft();
                foreach (OptionView view in views)
                {
                    view.Bind(service, draft);
                }
            }

            setSection<LanguageOptionPanel>("language-section", showLanguage);
            setSection<VideoOptionPanel>("video-section", showVideo);
            setSection<AudioOptionPanel>("audio-section", showAudio);
            setSection<ControlOptionPanel>("control-section", showControls);
            apply.enabled = true;
            cancel.enabled = true;
        }

        public void Hide()
        {
            if (window == null)
            {
                return;
            }

            isOpen = false;
            window.style.display = DisplayStyle.None;
            openButton.style.display = windowType == EWindowType.InGame
                ? DisplayStyle.Flex : DisplayStyle.None;

            // 숨겨진 창에서 키 재지정이나 입력 이벤트가 계속 처리되지 않게 한다.
            foreach (OptionView view in views)
            {
                view.enabled = false;
            }
        }

        private void ensureVisibleSection()
        {
            // 인게임 옵션은 적어도 하나의 카테고리를 표시해야 함
            if (windowType == EWindowType.InGame &&
                !showLanguage && !showVideo && !showAudio && !showControls)
            {
                showAudio = true;
            }
        }

        private void setSection<T>(string name, bool showInGame)
            where T : OptionView
        {
            bool visible = windowType == EWindowType.MainMenu || showInGame;
            optionPanel.Q(name).style.display =
                visible ? DisplayStyle.Flex : DisplayStyle.None;
            GetComponent<T>().enabled = visible;
        }
    }
}
