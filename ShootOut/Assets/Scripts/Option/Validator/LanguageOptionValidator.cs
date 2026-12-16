using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace ShootOut.Option
{
    public sealed class LanguageOptionValidator
        : IOptionValidator<LanguageOption>
    {
        public bool IsValid(LanguageOption option)
        {
            return TryResolve(option, out _);
        }

        public LanguageOption Repair(LanguageOption option)
        {
            if (option == null)
            {
                return OptionDefaults.DefaultLanguageOption();
            }

            if (!tryResolveLocaleCode(option.localeCode, out _))
            {
                option.localeCode = LanguageOption.DEFAULT_LOCALE; // 해당 Locale이 기본적으로 지원되어야 함
            }

            return option;
        }

        public bool TryResolve(LanguageOption option, out Locale locale)
        {
            return tryResolveLocaleCode(option?.localeCode, out locale);
        }

        private static bool tryResolveLocaleCode(
            string localeCode,
            out Locale locale)
        {
            locale = null;

            if (string.IsNullOrEmpty(localeCode))
            {
                return false;
            }

            locale = LocalizationSettings.AvailableLocales.GetLocale(localeCode);

            return locale != null;
        }
    }
}