using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Pseudo;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;

namespace ShootOut.Option
{
    public sealed class LanguageOptionPanel : OptionView
    {
        private const string LANGUAGE_DROPDOWN = "language-dropdown";
        private const string LANGUAGE_ENTRY = "Language";

        private DropdownField dropdown;

        protected override bool tryGetUIElements(VisualElement root)
        {
            dropdown = root?.Q<DropdownField>(LANGUAGE_DROPDOWN);

            if (dropdown == null)
            {
                Debug.LogError($"{LANGUAGE_DROPDOWN}이 없습니다.", this);
                return false;
            }

            return true;
        }

        protected override void initializeUI()
        {
            dropdown.SetEnabled(false);
        }

        protected override void registerUIEvents()
        {
            StartCoroutine(registerAfterLoading());
        }

        protected override void unregisterUIEvents()
        {
            dropdown?.UnregisterValueChangedCallback(onLanguageChanged);
        }

        protected override void clearUIElements()
        {
            dropdown = null;
        }

        protected override void refresh()
        {
            dropdown.SetValueWithoutNotify(GetDraft().languageOption.localeCode);
        }

        private IEnumerator loadLanguages()
        {
            Dictionary<string, string> names = new();

            foreach (Locale locale in LocalizationSettings.AvailableLocales.Locales)
            {
                if (locale == null || locale is PseudoLocale)
                {
                    continue;
                }

                var table = LocalizationSettings.StringDatabase
                    .GetTableAsync(OPTION_TABLE, locale);

                if (!table.IsDone)
                {
                    yield return table;
                }

                string localeName = locale.LocaleName;
                var stringTable = table.Result;
                names[locale.Identifier.Code] =
                    stringTable == null ?
                    localeName : stringTable.GetEntry(LANGUAGE_ENTRY)?.LocalizedValue ?? localeName;
            }

            string formatLanguage(string code)
            {
                return code != null &&
                    names.TryGetValue(code, out string name)
                    ? name : code;
            }

            dropdown.choices = new List<string>(names.Keys);
            dropdown.formatListItemCallback = formatLanguage;
            dropdown.formatSelectedValueCallback = formatLanguage;
        }

        private IEnumerator registerAfterLoading()
        {
            yield return loadLanguages();

            if (dropdown.choices.Count == 0)
            {
                yield break;
            }

            // 목록을 불러오는 동안 창이 닫혔을 수 있다.
            refreshIfBound();

            dropdown.RegisterValueChangedCallback(onLanguageChanged);
            dropdown.SetEnabled(true);
        }

        private void onLanguageChanged(ChangeEvent<string> evt)
        {
            if (GetDraft() != null && evt.target == dropdown &&
                (!dropdown.choices.Contains(evt.newValue) ||
                 !GetService().TryPreviewLanguage(GetDraft(), evt.newValue)))
            {
                refresh();
            }
        }
    }
}
