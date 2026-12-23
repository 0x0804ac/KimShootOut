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
        private DropdownField dropdown;

        private void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            dropdown = root.Q<DropdownField>("language-dropdown");
            if (dropdown == null)
            {
                Debug.LogError("언어 선택 드롭다운을 찾을 수 없습니다.", this);
                return;
            }

            dropdown.SetEnabled(false);
            StartCoroutine(initialize());
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            dropdown?.UnregisterValueChangedCallback(onLanguageChanged);
            dropdown = null;
        }

        protected override void refresh()
        {
            dropdown.SetValueWithoutNotify(GetDraft().languageOption.localeCode);
        }

        protected override void onInitialized()
        {
            StartCoroutine(loadLanguages());
        }

        private IEnumerator loadLanguages()
        {
            // 값은 로케일 코드로 유지하고 각 언어의 이름만 해당 언어로 표시한다.
            Dictionary<string, string> names = new();
            foreach (Locale locale in LocalizationSettings.AvailableLocales.Locales)
            {
                if (locale == null || locale is PseudoLocale)
                {
                    continue;
                }

                var table = LocalizationSettings.StringDatabase.GetTableAsync("Option", locale);
                if (!table.IsDone)
                {
                    yield return table;
                }

                names[locale.Identifier.Code] = table.Result == null ? null :
                    table.Result.GetEntry("Language")?.LocalizedValue ?? locale.LocaleName;
            }

            string formatLanguage(string code)
            {
                return code != null &&
                    names.TryGetValue(code, out string name) ? name : code;
            }

            dropdown.choices = new List<string>(names.Keys);
            dropdown.formatListItemCallback = formatLanguage;
            dropdown.formatSelectedValueCallback = formatLanguage;
            refresh();
            dropdown.RegisterValueChangedCallback(onLanguageChanged);
            dropdown.SetEnabled(names.Count > 0);
        }

        private void onLanguageChanged(ChangeEvent<string> evt)
        {
            if (dropdown.choices.Contains(evt.newValue))
            {
                GetDraft().languageOption.localeCode = evt.newValue;
            }
        }
    }
}
