using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShootOut.Option
{
    [RequireComponent(typeof(UIDocument))]
    public abstract class OptionView : MonoBehaviour
    {
        protected const string OPTION_TABLE = "Option";

        private OptionService service;
        private OptionDraft draft;
        private bool isInitialized;

        protected void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            if (!tryGetUIElements(root))
            {
                return;
            }

            isInitialized = true;
            initializeUI();
            registerUIEvents();
        }

        protected void OnDisable()
        {
            StopAllCoroutines();
            Unbind();

            if (isInitialized)
            {
                unregisterUIEvents();
                clearUIElements();
                isInitialized = false;
            }
        }

        public OptionDraft GetDraft()
        {
            return draft;
        }

        public OptionService GetService()
        {
            return service;
        }

        public void Bind(OptionService service, OptionDraft draft)
        {
            if (service == null)
            {
                throw new ArgumentNullException(nameof(service));
            }
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            Unbind();
            this.service = service;
            this.draft = draft;
            draft.Reset += refreshIfBound;
            refreshIfBound();
        }

        public void Unbind()
        {
            if (draft != null)
            {
                draft.Reset -= refreshIfBound;
            }
            draft = null;
            service = null;
        }

        // MainMenuOption: Bind 후 활성화
        // InGameOption: 활성화된 OptionView에 임시본 교체
        protected void refreshIfBound()
        {
            if (isInitialized && draft != null)
            {
                refresh();
            }
        }

        protected abstract bool tryGetUIElements(VisualElement root);

        protected virtual void initializeUI()
        {
            refreshIfBound();
        }

        protected virtual void registerUIEvents()
        {
            // 필요한 경우 구현
        }

        protected virtual void unregisterUIEvents()
        {
            // 필요한 경우 구현
        }

        protected virtual void clearUIElements()
        {
            // 객체 참조 정리
        }

        protected abstract void refresh();
    }
}
