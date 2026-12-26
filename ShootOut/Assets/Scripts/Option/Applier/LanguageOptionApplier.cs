using System;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace ShootOut.Option
{
    public sealed class LanguageOptionApplier : IOptionApplier<LanguageOption>
    {
        private readonly LanguageOptionValidator validator;

        public LanguageOptionApplier(LanguageOptionValidator validator)
        {
            this.validator = validator
                ?? throw new ArgumentNullException(nameof(validator));
        }

        public bool TryApply(LanguageOption option, out bool changed)
        {
            changed = false;
            if (!validator.TryResolve(option, out Locale target))
            {
                return false;
            }

            changed = ApplyResolved(target);
            return true;
        }

        internal bool ApplyResolved(Locale target)
        {
            Locale current = LocalizationSettings.SelectedLocale;
            if (current != null && current.Identifier == target.Identifier)
            {
                return false;
            }

            // 바로 취소하거나 연달아 선택해도 로딩 중인 언어표가 먼저 해제되지 않게 한다.
#if !UNITY_WEBGL || UNITY_EDITOR
            var loading = LocalizationSettings.InitializationOperation;
            if (!loading.IsDone)
            {
                loading.WaitForCompletion();
            }
#endif

            LocalizationSettings.SelectedLocale = target;
            return true;
        }
    }
}
