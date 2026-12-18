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

            LocalizationSettings.SelectedLocale = target;
            return true;
        }
    }
}
