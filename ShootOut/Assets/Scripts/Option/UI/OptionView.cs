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
            if (service == null || draft == null)
            {
                Debug.LogError("서비스와 임시본 객체가 Bind 되지 않았습니다:", this);
                return;
            }

            VisualElement root = GetComponent<UIDocument>().rootVisualElement;

            if (!tryGetUIElements(root))
            {
                // Debug.LogError("UI 요소 참조에 실패했습니다:", this);
                return;
            }

            draft.Reset += refresh;

            initializeUI();
            registerUIEvents();

            isInitialized = true;
        }

        protected void OnDisable()
        {
            StopAllCoroutines();

            if (isInitialized)
            {
                draft.Reset -= refresh;

                unregisterUIEvents();
                clearUIElements();

                isInitialized = false;
            }

            service = null;
            draft = null;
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
            this.service = service
                ?? throw new ArgumentNullException(nameof(service));
            this.draft = draft
                ?? throw new ArgumentNullException(nameof(draft));
        }

        protected void setDraft(OptionDraft value)
        {
            draft = value;
        }

        protected void setService(OptionService value)
        {
            service = value;
        }

        protected abstract bool tryGetUIElements(VisualElement root);

        protected virtual void initializeUI()
        {
            refresh();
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
