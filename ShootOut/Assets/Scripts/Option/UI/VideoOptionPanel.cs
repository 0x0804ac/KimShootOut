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
        private const string SCREEN_MODE_DROPDOWN = "screen-mode-dropdown";
        private const string RESOLUTION_DROPDOWN = "resolution-dropdown";
        private const string EXCLUSIVE_KEY = "Video_DisplayMode_Fullscreen";
        private const string BORDERLESS_KEY = "Video_DisplayMode_Borderless";
        private const string WINDOWED_KEY = "Video_DisplayMode_Windowed";

        private readonly List<FullScreenMode> screenModes = new();
        private List<Resolution> resolutions = new();
        private DropdownField screenModeDropdown;
        private DropdownField resolutionDropdown;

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

        protected override bool tryGetUIElements(VisualElement root)
        {
            screenModeDropdown = root?.Q<DropdownField>(SCREEN_MODE_DROPDOWN);
            resolutionDropdown = root?.Q<DropdownField>(RESOLUTION_DROPDOWN);
            if (screenModeDropdown == null || resolutionDropdown == null)
            {
                Debug.LogError(
                    $"{SCREEN_MODE_DROPDOWN} 또는 {RESOLUTION_DROPDOWN}이 없습니다.", this);
                return false;
            }

            return true;
        }

        protected override void initializeUI()
        {
            screenModeDropdown.SetEnabled(false);
            resolutionDropdown.SetEnabled(false);

            refreshScreenModes(LocalizationSettings.SelectedLocale);
            RefreshResolutions();
        }

        protected override void registerUIEvents()
        {
            screenModeDropdown.RegisterValueChangedCallback(onScreenModeChanged);
            resolutionDropdown.RegisterValueChangedCallback(onResolutionChanged);

            LocalizationSettings.SelectedLocaleChanged += refreshScreenModes;
            Display.onDisplaysUpdated += RefreshResolutions;
        }

        protected override void unregisterUIEvents()
        {
            Display.onDisplaysUpdated -= RefreshResolutions;
            LocalizationSettings.SelectedLocaleChanged -= refreshScreenModes;

            screenModeDropdown?.UnregisterValueChangedCallback(onScreenModeChanged);
            resolutionDropdown?.UnregisterValueChangedCallback(onResolutionChanged);
        }

        protected override void clearUIElements()
        {
            screenModeDropdown = null;
            resolutionDropdown = null;
        }

        protected override void refresh()
        {
            showScreenMode();
            showResolution();
        }

        private void refreshScreenModes(Locale locale)
        {
            var table = LocalizationSettings.StringDatabase.GetTable(OPTION_TABLE, locale);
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

            addMode(FullScreenMode.ExclusiveFullScreen, EXCLUSIVE_KEY);
            addMode(FullScreenMode.FullScreenWindow, BORDERLESS_KEY);
            // addMode(FullScreenMode.MaximizedWindow, MAXIMIZED_KEY);
            addMode(FullScreenMode.Windowed, WINDOWED_KEY);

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
            int index = resolutions.FindIndex(
                r => r.width == video.width && r.height == video.height);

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
            return formatResolution(resolution.width, resolution.height);
            // RefreshRate rate = resolution.refreshRateRatio;
            /* return rate.numerator > 0 && rate.denominator > 0
                ? $"{size} ({rate.value:0.##} Hz) : size; */
        }

        private static string formatResolution(int width, int height)
        {
            return $"{width} × {height}";
        }
    }
}
