using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace ShootOut.Option
{
    public sealed class LanguageOptionValidator : IOptionValidator<LanguageOption>
    {
        public bool IsValid(LanguageOption option)
        {
            return TryResolve(option, out _);
        }

        public LanguageOption Repair(LanguageOption option)
        {
            if (!IsValid(option))
            {
                if (option == null)
                {
                    return OptionDefaults.DefaultLanguageOption();
                }

                option.localeCode = LanguageOption.DEFAULT_LOCALE;
            }

            return option;
        }

        public bool TryResolve(LanguageOption option, out Locale locale)
        {
            locale = null;

            if (option == null)
            {
                return false;
            }

            string localeCode = option.localeCode;
            if (string.IsNullOrEmpty(localeCode))
            {
                return false;
            }

            return LocalizationSettings.AvailableLocales.GetLocale(localeCode) != null;
        }
    }
}
