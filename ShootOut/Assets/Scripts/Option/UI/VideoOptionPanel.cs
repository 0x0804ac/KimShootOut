using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;

namespace ShootOut.Option
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class VideoOptionPanel : MonoBehaviour
    {
        private readonly List<FullScreenMode> screenModes = new();
        private List<Resolution> resolutions = new();
        private DropdownField screenModeDropdown;
        private DropdownField resolutionDropdown;
        private OptionDraft draft;

        private void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            DropdownField modeField = root.Q<DropdownField>("screen-mode-dropdown");
            DropdownField resolutionField = root.Q<DropdownField>("resolution-dropdown");
            if (modeField == null || resolutionField == null)
            {
                Debug.LogError("화면 모드 또는 해상도 드롭다운을 찾을 수 없습니다.", this);
                return;
            }

            modeField.SetEnabled(false);
            resolutionField.SetEnabled(false);
            StartCoroutine(initialize(modeField, resolutionField));
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            Display.onDisplaysUpdated -= RefreshResolutions;
            LocalizationSettings.SelectedLocaleChanged -= refreshScreenModes;
            screenModeDropdown?.UnregisterValueChangedCallback(onScreenModeChanged);
            resolutionDropdown?.UnregisterValueChangedCallback(onResolutionChanged);
            screenModeDropdown = null;
            resolutionDropdown = null;
        }

        public OptionDraft GetDraft()
        {
            return draft;
        }

        public void Bind(OptionDraft draft)
        {
            this.draft = draft ?? throw new ArgumentNullException(nameof(draft));
            if (screenModeDropdown != null)
            {
                showScreenMode();
                showResolution();
            }
        }

        public void RefreshResolutions()
        {
            if (resolutionDropdown == null)
            {
                return;
            }

            resolutions = GetAvailableResolutions();
            resolutionDropdown.choices = resolutions.ConvertAll(formatResolution);
            showResolution();
            resolutionDropdown.SetEnabled(resolutions.Count > 0);
        }

        private IEnumerator initialize(DropdownField modeField, DropdownField resolutionField)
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

            draft ??= service.CreateDraft();
            screenModeDropdown = modeField;
            resolutionDropdown = resolutionField;
            refreshScreenModes(LocalizationSettings.SelectedLocale);
            RefreshResolutions();

            screenModeDropdown.RegisterValueChangedCallback(onScreenModeChanged);
            resolutionDropdown.RegisterValueChangedCallback(onResolutionChanged);
            LocalizationSettings.SelectedLocaleChanged += refreshScreenModes;
            Display.onDisplaysUpdated += RefreshResolutions;
        }

        private void refreshScreenModes(Locale locale)
        {
            var table = LocalizationSettings.StringDatabase.GetTable("Option", locale);
            List<string> choices = new();
            screenModes.Clear();

            void addMode(FullScreenMode mode, string key)
            {
                if (VideoOptionValidator.IsValidScreenMode(mode))
                {
                    screenModes.Add(mode);
                    string label = table == null ? null : table.GetEntry(key)?.LocalizedValue;
                    choices.Add(label ?? mode.ToString());
                }
            }

            addMode(FullScreenMode.ExclusiveFullScreen, "Video_DisplayMode_Fullscreen");
            addMode(FullScreenMode.FullScreenWindow, "Video_DisplayMode_Borderless");
            // addMode(FullScreenMode.MaximizedWindow, "Video_DisplayMode_Maximized");
            addMode(FullScreenMode.Windowed, "Video_DisplayMode_Windowed");

            screenModeDropdown.choices = choices;
            showScreenMode();
            screenModeDropdown.SetEnabled(choices.Count > 0);
        }

        private void showScreenMode()
        {
            int index = screenModes.IndexOf(draft.videoOption.screenMode);
            screenModeDropdown.SetValueWithoutNotify(
                index >= 0 ? screenModeDropdown.choices[index] : string.Empty);
        }

        private void showResolution()
        {
            VideoOption video = draft.videoOption;
            int index = resolutions.FindIndex(r => r.width == video.width && r.height == video.height);

            // 모니터가 바뀌어 기존 크기가 목록에서 사라져도 임시본은 그대로 둔다.
            resolutionDropdown.SetValueWithoutNotify(
                index >= 0 ? resolutionDropdown.choices[index] : $"{video.width} × {video.height}");
        }

        private void onScreenModeChanged(ChangeEvent<string> evt)
        {
            int index = screenModeDropdown.index;
            if (evt.target == screenModeDropdown && index >= 0)
            {
                draft.videoOption.screenMode = screenModes[index];
            }
        }

        private void onResolutionChanged(ChangeEvent<string> evt)
        {
            int index = resolutionDropdown.index;
            if (evt.target == resolutionDropdown && index >= 0)
            {
                Resolution resolution = resolutions[index];
                draft.videoOption.width = resolution.width;
                draft.videoOption.height = resolution.height;
            }
        }

        public static List<Resolution> GetAvailableResolutions()
        {
            return Screen.resolutions
                .GroupBy(r => (r.width, r.height))
                .Select(group => group.OrderByDescending(r => r.refreshRateRatio.value).First())
                .ToList();
        }

        private static string formatResolution(Resolution resolution)
        {
            string size = $"{resolution.width} × {resolution.height}";
            // RefreshRate rate = resolution.refreshRateRatio;
            // return rate.numerator > 0 && rate.denominator > 0 ? $"{size} ({rate.value:0.##} Hz) : size;
            return size;
        }
    }
}
