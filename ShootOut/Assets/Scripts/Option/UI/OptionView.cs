using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShootOut.Option
{
    [RequireComponent(typeof(UIDocument))]
    public abstract class OptionView : MonoBehaviour
    {
        private OptionDraft draft;
        private OptionService service;

        protected virtual void OnDisable()
        {
            StopAllCoroutines();
            if (service != null)
            {
                draft.Reset -= refresh;
                service = null;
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

        // 상위 패널이 초기화 전후 어느 시점에든 같은 임시본을 전달할 수 있다.
        public void Bind(OptionDraft draft)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            if (service != null)
            {
                this.draft.Reset -= refresh;
            }

            setDraft(draft);
            if (service != null)
            {
                draft.Reset += refresh;
                refresh();
            }
        }

        protected void setDraft(OptionDraft value)
        {
            draft = value;
        }

        protected void setService(OptionService value)
        {
            service = value;
        }

        protected IEnumerator initialize()
        {
            OptionManager manager = OptionManager.GetInstance();
            Task initialization = manager.InitializeAsync();
            while (!initialization.IsCompleted)
            {
                yield return null;
            }

            if (initialization.IsCompletedSuccessfully)
            {
                setService(manager.GetService());
                draft ??= getDocumentDraft();
                draft.Reset += refresh;
                onInitialized();
            }
        }

        private OptionDraft getDocumentDraft()
        {
            // 따로 Bind하지 않으면 같은 UIDocument의 패널과 버튼끼리만 공유한다.
            foreach (OptionView view in GetComponents<OptionView>())
            {
                if (view.draft != null)
                {
                    return view.draft;
                }
            }

            return service.CreateDraft();
        }

        protected virtual void onInitialized()
        {
            refresh();
        }

        protected abstract void refresh();
    }
}
