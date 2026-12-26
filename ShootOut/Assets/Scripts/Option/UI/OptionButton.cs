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

        protected void LateUpdate()
        {
            refreshIfBound();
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
            OptionService service = GetService();
            return service != null && service.IsInitialized() &&
                !service.IsApplying() && service.HasChanges(GetDraft());
        }

        private void onClicked()
        {
            if (canExecute())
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
