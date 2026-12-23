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

        protected void OnEnable()
        {
            button = GetComponent<UIDocument>().rootVisualElement.Q<Button>(GetButtonName());
            if (button == null)
            {
                Debug.LogError($"옵션 버튼을 찾을 수 없습니다. {GetButtonName()}", this);
                return;
            }

            button.SetEnabled(false);
            button.clicked += onClicked;
            StartCoroutine(initialize());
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

        protected void LateUpdate()
        {
            // 임시본의 필드를 직접 수정하거나 원래 값으로 돌린 경우도 확인한다.
            if (GetService() != null)
            {
                refresh();
            }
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

        protected abstract void execute(OptionService service, OptionDraft draft);
    }
}
