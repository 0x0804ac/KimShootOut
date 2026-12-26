using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace ShootOut.Option
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    [RequireComponent(typeof(LanguageOptionPanel),
                  typeof(VideoOptionPanel),
                  typeof(AudioOptionPanel))]
    [RequireComponent(typeof(ControlOptionPanel),
                  typeof(ApplyButton),
                  typeof(CancelButton))]
    public sealed class MainMenuOption : MonoBehaviour
    {
        private const string MAIN_MENU_SCENE = "MainMenu";
        private const string TOP_PANEL = "top-panel";
        private const string OPTION_PANEL = "option-panel";
        private const string MENU_BUTTON_CLASS = "menu-button";

        private Button menuButton;
        private OptionView[] views;

        private OptionService service;
        private OptionDraft draft;

        private void OnEnable()
        {
            if (!tryInitializeControls())
            {
                return;
            }

            menuButton.clicked += returnToMenu;
            StartCoroutine(initializeOption());
        }

        private void OnDisable()
        {
            if (menuButton != null)
            {
                menuButton.clicked -= returnToMenu;
            }

            // 초기화 중일 경우 중단
            StopAllCoroutines();
            service?.EndPreview(draft);

            if (views != null)
            {
                foreach (OptionView view in views)
                {
                    if (view != null)
                    {
                        view.enabled = false;
                    }
                }
            }

            menuButton = null;
            views = null;

            draft = null;
            service = null;
        }

        public void Show()
        {
            if (views == null || draft != null)
            {
                return;
            }

            service = OptionManager.GetInstance().GetService();
            if (!service.IsInitialized())
            {
                return;
            }

            draft = service.CreateDraft();
            // 모든 OptionView에 같은 임시본을 연결한다.
            foreach (OptionView view in views)
            {
                view.Bind(service, draft);
            }
            // 모든 OptionView의 임시본 연결 이후에 활성화한다.
            foreach (OptionView view in views)
            {
                view.enabled = true;
            }
        }

        private bool tryInitializeControls()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;

            VisualElement topPanel = root?.Q(TOP_PANEL);
            VisualElement optionPanel = root?.Q(OPTION_PANEL);

            menuButton = topPanel?.Q<Button>(className: MENU_BUTTON_CLASS);

            ScrollView optionScrollView = optionPanel?.Q<ScrollView>();
            ScrollView controlList = optionScrollView?.Q<ScrollView>(
                ControlOptionPanel.CONTROL_LIST);

            if (menuButton == null ||
                optionScrollView == null ||
                controlList == null)
            {
                Debug.LogError("메인 메뉴 옵션 UI 요소를 찾을 수 없습니다.", this);
                return false;
            }

            // menuButton.SetEnabled(true);

            optionScrollView.scrollOffset = Vector2.zero;

            controlList.style.maxHeight = StyleKeyword.None;
            controlList.nestedInteractionKind =
                ScrollView.NestedInteractionKind.ForwardScrolling;

            views = GetComponents<OptionView>();

            return true;
        }

        private IEnumerator initializeOption()
        {
            OptionManager manager = OptionManager.GetInstance();
            Task initialization = manager.InitializeAsync();

            // 초기화가 완료될 때까지 대기
            while (!initialization.IsCompleted)
            {
                yield return null;
            }

            if (initialization.IsCompletedSuccessfully)
            {
                Show();
            }
        }

        private void returnToMenu()
        {
            // 중복 클릭 방지 (이 객체를 재사용하려면 다시 활성화 해야 함)
            menuButton.SetEnabled(false);

            // OnDisable() 호출 유도
            enabled = false;

            SceneManager.LoadSceneAsync(
                MAIN_MENU_SCENE,
                LoadSceneMode.Single);
        }
    }
}
