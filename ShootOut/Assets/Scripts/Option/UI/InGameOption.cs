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
            if (!tryInitializeControls())
            {
                return;
            }

            showButton.SetEnabled(false);
            setWindowVisible(false);
            registerEvents();
            StartCoroutine(initializeOption());
        }

        private void OnDisable()
        {
            StopAllCoroutines();

            if (views == null)
            {
                return;
            }

            unregisterEvents();
            Hide();
            setViewsEnabled(false);
            showButton.SetEnabled(false);
            clearControls();
        }

        public void Show()
        {
            if (draft != null || service == null || !service.IsInitialized())
            {
                return;
            }

            beginEditing();
            setWindowVisible(true);
            optionScrollView.scrollOffset = Vector2.zero;
        }

        public void Hide()
        {
            if (draft == null)
            {
                return;
            }

            closeDropdown();
            endEditing();
            setWindowVisible(false);
        }

        private bool tryInitializeControls()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            panelRoot = root?.panel?.visualTree;
            showOptionPanel = root?.Q(SHOW_OPTION);
            showButton = showOptionPanel?.Q<Button>(SHOW_BUTTON);
            contentPanel = root?.Q(CONTENT_PANEL);
            optionScrollView = contentPanel?.Q<ScrollView>(OPTION_SCROLL_VIEW);
            if (panelRoot == null ||
                showButton == null ||
                optionScrollView == null)
            {
                Debug.LogError("인게임 옵션 UI 요소를 찾을 수 없습니다.", this);
                return false;
            }

            showOptionPanel.pickingMode = PickingMode.Ignore;
            apply = GetComponent<ApplyButton>();
            cancel = GetComponent<CancelButton>();
            views = new OptionView[]
            {
                GetComponent<LanguageOptionPanel>(),
                GetComponent<AudioOptionPanel>(),
                apply,
                cancel
            };
            return true;
        }

        private void registerEvents()
        {
            showButton.clicked += Show;
            apply.Executed += onExecuted;
            cancel.Executed += onExecuted;

            // 드롭다운 팝업은 UIDocument 외부에 생성되므로 패널에서 입력을 받는다.
            panelRoot.RegisterCallback<PointerDownEvent>(
                onPointerDown,
                TrickleDown.TrickleDown);
        }

        private void unregisterEvents()
        {
            showButton.clicked -= Show;
            apply.Executed -= onExecuted;
            cancel.Executed -= onExecuted;

            panelRoot.UnregisterCallback<PointerDownEvent>(
                onPointerDown,
                TrickleDown.TrickleDown);
        }

        private void clearControls()
        {
            root = null;
            panelRoot = null;
            showOptionPanel = null;
            showButton = null;
            contentPanel = null;
            optionScrollView = null;
            apply = null;
            cancel = null;
            views = null;
            service = null;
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
                setViewsEnabled(true);
                showButton.SetEnabled(true);
            }
        }

        private void setViewsEnabled(bool value)
        {
            foreach (OptionView view in views)
            {
                view.enabled = value;
            }
        }

        private void beginEditing()
        {
            // 옵션 창을 열 때마다 새 임시본을 공유한다.
            draft = service.CreateDraft();

            foreach (OptionView view in views)
            {
                view.Bind(service, draft);
            }
        }

        private void endEditing()
        {
            service.EndPreview(draft);

            foreach (OptionView view in views)
            {
                view.Unbind();
            }

            // 옵션 창을 닫을 때 임시본을 폐기한다.
            draft = null;
        }

        private void setWindowVisible(bool visible)
        {
            showOptionPanel.style.display = visible ? DisplayStyle.None : DisplayStyle.Flex;
            contentPanel.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

            // 창이 닫혀 있을 때 전체 화면 컨테이너가 게임 입력을 가로채지 않게 한다.
            root.pickingMode = visible ? PickingMode.Position : PickingMode.Ignore;
        }

        private void closeDropdown()
        {
            if (panelRoot.focusController?.focusedElement is VisualElement focused &&
                isDropdownContent(focused))
            {
                using NavigationCancelEvent evt = NavigationCancelEvent.GetPooled();
                evt.target = focused;
                focused.SendEvent(evt);
            }
        }

        private void onExecuted()
        {
            // 적용에 실패해 편집 중인 값이 남아 있으면 창을 유지한다.
            if (draft != null && service.IsInitialized() && !service.HasChanges(draft))
            {
                Hide();
            }
        }

        private void onPointerDown(PointerDownEvent evt)
        {
            if (draft == null || contentPanel.worldBound.Contains(evt.position) ||
                evt.target is VisualElement target && isDropdownContent(target))
            {
                return;
            }

            // 옵션 영역 바깥을 클릭하여 적용하지 않고 옵션 창을 닫는다.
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
