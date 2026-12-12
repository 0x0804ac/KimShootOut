using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace ShootOut.Option
{
    public sealed class LanguageOptionApplier : IOptionApplier<LanguageOption>
    {
        private readonly LanguageOptionValidator validator;

        public LanguageOptionApplier(LanguageOptionValidator validator)
        {
            this.validator = validator;
        }

        public bool TryApply(LanguageOption option, out bool changed)
        {
            changed = false;

            if (!validator.TryResolve(option, out Locale target))
            {
                return false;
            }

            Locale current = LocalizationSettings.SelectedLocale;
            if (current != null && current.Identifier == target.Identifier)
            {
                return true; // 해당 언어가 이미 선택되어 있음
            }

            LocalizationSettings.SelectedLocale = target;
            changed = true;
            return true;
        }
        /*
        // 메모
        // 초기화 작업이 완료될 때까지 기다리는 Coroutine
        IEnumerator Start()
        {
            yield return LocalizationSettings.InitializationOperation;

            Debug.Log("Initialization Completed");
        }
        
        public bool isLocalizationReady()
        {
            AsyncOperationHandle<LocalizationSettings> operation = LocalizationSettings.InitializationOperation;
            return operation.IsDone && operation.Status == AsyncOperationStatus.Succeeded;
        }

        // 활용 예시
        private System.Collections.IEnumerator Start()
        {
            var operation = LocalizationSettings.InitializationOperation;

            if (!operation.IsDone) yield return operation;

            if (operation.Status != AsyncOperationStatus.Succeeded)
            {
                UnityEngine.Debug.LogError($"Localization 초기화 실패: {operation.OperationException}");
                yield break;
            }

            // 여기서 저장된 언어 옵션을 적용합니다.
        }
        */
    }
}
