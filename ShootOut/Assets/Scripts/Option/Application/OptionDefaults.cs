using UnityEngine;

namespace ShootOut.Option
{
    public static class OptionDefaults
    {
        public const string DEFAULT_LOCALE_CODE = "ko";

        public static OptionData Create()
        {
            Resolution current = Screen.currentResolution;

            return new OptionData(
                DefaultLanguageOption(),
                DefaultVideoOption(),
                DefaultAudioOption(),
                DefaultControlOption(),
                DefaultAccessibilityOption());
        }

        public static LanguageOption DefaultLanguageOption()
        {
            return new LanguageOption(DEFAULT_LOCALE_CODE);
        }

        public static VideoOption DefaultVideoOption()
        {
            Resolution current = Screen.currentResolution;

            return new VideoOption(
                FullScreenMode.FullScreenWindow,
                new ResolutionOption(
                    current.width,
                    current.height,
                    current.refreshRateRatio.numerator,
                    current.refreshRateRatio.denominator));
        }

        public static AudioOption DefaultAudioOption()
        {
            return new AudioOption();
        }

        public static ControlOption DefaultControlOption()
        {
            return new ControlOption();
        }

        public static AccessibilityOption DefaultAccessibilityOption()
        {
            return new AccessibilityOption(new ShakeOption());
        }
    }
}
