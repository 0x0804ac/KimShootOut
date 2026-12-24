using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShootOut.Option
{
    public abstract class OptionButton : OptionView
    {
        private Button button;

        internal event Action Executed;

        protected abstract string GetButtonName();
        /*
        protected override void OnEnable()
        {
            button = GetComponent<UIDocument>().rootVisualElement.Q<Button>(GetButtonName());
            if (button == null)
            {
                Debug.LogError($"옵션 버튼을 찾을 수 없습니다. {GetButtonName()}", this);
                return;
            }

            button.SetEnabled(false);
            button.clicked += onClicked;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (button != null)
            {
                button.clicked -= onClicked;
                button.SetEnabled(false);
                button = null;
            }
        }
        */
        protected void LateUpdate()
        {
            if (button != null && GetService() != null)
            {
                refresh();
            }
        }

        protected override bool tryGetUIElements(VisualElement root)
        {
            button = root?.Q<Button>(GetButtonName());

            if (button == null)
            {
                Debug.LogError($"{GetButtonName()}이 없습니다.", this);
                return false;
            }

            return true;
        }

        protected override void initializeUI()
        {
            base.initializeUI();
        }

        protected override void registerUIEvents()
        {
            button.clicked += onClicked;
        }

        protected override void unregisterUIEvents()
        {
            button.clicked -= onClicked;
        }

        protected override void clearUIElements()
        {
            button.SetEnabled(false);
            button = null;
        }

        protected override void refresh()
        {
            bool canClick = canExecute();

            if (button.enabledSelf != canClick)
            {
                button.SetEnabled(canClick);
            }
        }

        private bool canExecute()
        {
            return GetService().IsInitialized() &&
                !GetService().IsApplying() &&
                GetService().HasChanges(GetDraft());
        }

        private void onClicked()
        {
            if (GetService() != null && canExecute())
            {
                execute(GetService(), GetDraft());
                Executed?.Invoke();
            }
        }

        protected abstract void execute(
            OptionService service,
            OptionDraft draft);
    }
}
