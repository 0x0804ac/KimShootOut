using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;

namespace ShootOut.Option
{
    public sealed class VideoOptionPanel : OptionView
    {
        private readonly List<FullScreenMode> screenModes = new();
        private List<Resolution> resolutions = new();
        private DropdownField screenModeDropdown;
        private DropdownField resolutionDropdown;

        private void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            screenModeDropdown = root.Q<DropdownField>("screen-mode-dropdown");
            resolutionDropdown = root.Q<DropdownField>("resolution-dropdown");
            if (screenModeDropdown == null || resolutionDropdown == null)
            {
                Debug.LogError("화면 모드 또는 해상도 드롭다운을 찾을 수 없습니다.", this);
                return;
            }

            screenModeDropdown.SetEnabled(false);
            resolutionDropdown.SetEnabled(false);
            StartCoroutine(initialize());
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Display.onDisplaysUpdated -= RefreshResolutions;
            LocalizationSettings.SelectedLocaleChanged -= refreshScreenModes;
            screenModeDropdown?.UnregisterValueChangedCallback(onScreenModeChanged);
            resolutionDropdown?.UnregisterValueChangedCallback(onResolutionChanged);
            screenModeDropdown = null;
            resolutionDropdown = null;
        }

        protected override void refresh()
        {
            showScreenMode();
            showResolution();
        }

        public void RefreshResolutions()
        {
            if (GetService() == null)
            {
                return;
            }

            resolutions = GetAvailableResolutions();
            resolutionDropdown.choices = resolutions.ConvertAll(formatResolution);
            showResolution();
            resolutionDropdown.SetEnabled(resolutions.Count > 0);
        }

        protected override void onInitialized()
        {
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
            int index = screenModes.IndexOf(GetDraft().videoOption.screenMode);
            screenModeDropdown.SetValueWithoutNotify(
                index >= 0 ? screenModeDropdown.choices[index] : string.Empty);
        }

        private void showResolution()
        {
            VideoOption video = GetDraft().videoOption;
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
                GetDraft().videoOption.screenMode = screenModes[index];
            }
        }

        private void onResolutionChanged(ChangeEvent<string> evt)
        {
            int index = resolutionDropdown.index;
            if (evt.target == resolutionDropdown && index >= 0)
            {
                Resolution resolution = resolutions[index];
                GetDraft().videoOption.width = resolution.width;
                GetDraft().videoOption.height = resolution.height;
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
