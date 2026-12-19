using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Pseudo;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;

namespace ShootOut.Option
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class LanguageOptionPanel : MonoBehaviour
    {
        private DropdownField dropdown;
        private OptionDraft draft;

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

        private void OnDisable()
        {
            StopAllCoroutines();
            dropdown?.UnregisterValueChangedCallback(onLanguageChanged);
            dropdown = null;
        }

        public OptionDraft GetDraft()
        {
            return draft;
        }

        public void Bind(OptionDraft draft)
        {
            SetDraft(draft ?? throw new ArgumentNullException(nameof(draft)));
            dropdown?.SetValueWithoutNotify(GetDraft().languageOption.localeCode);
        }

        private void SetDraft(OptionDraft value)
        {
            draft = value;
        }

        private IEnumerator initialize()
        {
            OptionService service = OptionManager.GetInstance().GetService();
            Task initialization = service.InitializeAsync();
            while (!initialization.IsCompleted)
            {
                yield return null;
            }

            if (!initialization.IsCompletedSuccessfully)
            {
                yield break;
            }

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
            Bind(GetDraft() ?? service.CreateDraft());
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
