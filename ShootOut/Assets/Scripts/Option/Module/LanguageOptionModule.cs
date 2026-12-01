using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace ShootOut.Option
{
    public sealed class LanguageOptionModule : IOptionModule
    {
        public bool Validate(OptionData data)
        {
            return data.language != null &&
                !string.IsNullOrWhiteSpace(data.language.localeCode);
        }
        
        public void Apply(OptionData data)
        {
            string locale = data.language.localeCode;

            /* Localization 초기화 여부를 확인하고 비동기적으로 Locale을 적용해야 한다. */
            if (LocalizationSettings.InitializationOperation.IsDone)
            {
                applyLocale(data.language.localeCode);
            }
            else
            {
                LocalizationSettings.InitializationOperation.Completed += _ =>
                {
                    applyLocale(data.language.localeCode);
                };
            }
        }

        public void ApplyDefault(OptionData data)
        {
            if (data.language == null)
            {
                data.language = OptionDefaults.DefaultLanguageOption();
            }
            else
            {
                data.language.localeCode = OptionDefaults.DEFAULT_LOCALE_CODE;
            }

            Apply(data);
        }

        private void applyLocale(string localeCode)
        {
            Locale locale = LocalizationSettings.AvailableLocales.GetLocale(localeCode);
            if (locale != null)
            {
                LocalizationSettings.SelectedLocale = locale;
            }
        }
    }
}
