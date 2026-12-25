using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShootOut.Option
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-1)]
    [RequireComponent(typeof(UIDocument))]
    [RequireComponent(typeof(LanguageOptionPanel), typeof(AudioOptionPanel))]
    [RequireComponent(typeof(ApplyButton), typeof(CancelButton))]
    public sealed class InGameOption : MonoBehaviour
    {
        private const string SHOW_OPTION = "show-option";
        private const string SHOW_BUTTON = "show-button";
        private const string CONTENT_PANEL = "content-panel";
        private const string OPTION_SCROLL_VIEW = "option-scroll-view";

        private VisualElement root;
        private VisualElement panelRoot;
        private VisualElement showOptionPanel;
        private Button showButton;
        private VisualElement contentPanel;
        private ScrollView optionScrollView;

        private ApplyButton apply;
        private CancelButton cancel;
        private OptionView[] views;

        private OptionService service;
        private OptionDraft draft;

        private void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            showOptionPanel = root?.Q(SHOW_OPTION);
            showButton = showOptionPanel?.Q<Button>(SHOW_BUTTON);
            contentPanel = root?.Q(CONTENT_PANEL);
            optionScrollView = contentPanel?.Q<ScrollView>(OPTION_SCROLL_VIEW);
            if (showButton == null || optionScrollView == null)
            {
                Debug.LogError($"{SHOW_BUTTON} 또는 {OPTION_SCROLL_VIEW}를 찾을 수 없습니다.", this);
                return;
            }

            apply = GetComponent<ApplyButton>();
            cancel = GetComponent<CancelButton>();
            views = new OptionView[]
            {
                GetComponent<LanguageOptionPanel>(),
                GetComponent<AudioOptionPanel>(),
                apply,
                cancel
            };

            // 창이 닫혀 있을 때 화면 전체를 덮는 컨테이너가 게임 입력을 가로채지 않게 한다.
            showOptionPanel.pickingMode = PickingMode.Ignore;
            Hide();
            showButton.SetEnabled(false);
            showButton.clicked += Show;
            apply.Executed += onExecuted;
            cancel.Executed += onExecuted;
            StartCoroutine(initializeOption());
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (views == null)
            {
                return;
            }

            showButton.clicked -= Show;
            apply.Executed -= onExecuted;
            cancel.Executed -= onExecuted;
            Hide();
            showButton.SetEnabled(false);
            views = null;
            service = null;
        }

        public void Show()
        {
            if (draft != null || service == null || !service.IsInitialized())
            {
                return;
            }

            // 닫혀 있는 동안 확정된 값까지 포함하여 열 때마다 새 임시본을 공유한다.
            draft = service.CreateDraft();
            foreach (OptionView view in views)
            {
                view.Bind(service, draft);
            }

            showOptionPanel.style.display = DisplayStyle.None;
            contentPanel.style.display = DisplayStyle.Flex;
            root.pickingMode = PickingMode.Position;
            // 드롭다운 팝업은 UIDocument 외부에 생성되므로 같은 패널에서 입력을 받는다.
            panelRoot = root.panel.visualTree;
            panelRoot.RegisterCallback<PointerDownEvent>(
                onPointerDown,
                TrickleDown.TrickleDown);
            optionScrollView.scrollOffset = Vector2.zero;
            foreach (OptionView view in views)
            {
                view.enabled = true;
            }
        }

        public void Hide()
        {
            if (views == null)
            {
                return;
            }

            panelRoot?.UnregisterCallback<PointerDownEvent>(
                onPointerDown,
                TrickleDown.TrickleDown);
            if (panelRoot?.focusController?.focusedElement is VisualElement focused &&
                isDropdownContent(focused))
            {
                // 외부에서 Hide()를 호출해도 팝업이 패널에 남지 않게 한다.
                using NavigationCancelEvent evt = NavigationCancelEvent.GetPooled();
                evt.target = focused;
                focused.SendEvent(evt);
            }
            panelRoot = null;
            foreach (OptionView view in views)
            {
                view.enabled = false;
            }

            draft = null;
            contentPanel.style.display = DisplayStyle.None;
            showOptionPanel.style.display = DisplayStyle.Flex;
            root.pickingMode = PickingMode.Ignore;
        }

        private IEnumerator initializeOption()
        {
            OptionManager manager = OptionManager.GetInstance();
            Task initialization = manager.InitializeAsync();
            while (!initialization.IsCompleted)
            {
                yield return null;
            }

            if (initialization.IsCompletedSuccessfully)
            {
                service = manager.GetService();
                showButton.SetEnabled(true);
            }
        }

        private void onExecuted()
        {
            // 적용에 실패해 편집 중인 값이 남아 있으면 창을 유지한다.
            if (service.IsInitialized() && !service.HasChanges(draft))
            {
                Hide();
            }
        }

        private void onPointerDown(PointerDownEvent evt)
        {
            if (contentPanel.worldBound.Contains(evt.position) ||
                evt.target is VisualElement target && isDropdownContent(target))
            {
                return;
            }

            Hide();
        }

        private static bool isDropdownContent(VisualElement element)
        {
            // 팝업의 자식은 선택 영역이고, 팝업 루트 자체는 화면을 덮는 배경이다.
            for (VisualElement parent = element.parent; parent != null; parent = parent.parent)
            {
                if (parent.ClassListContains(GenericDropdownMenu.ussClassName))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
