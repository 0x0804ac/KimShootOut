using UnityEngine;

namespace ShootOut.Option
{
    public static class OptionDefaults
    {
        private static readonly Option sDefaultOption = new()
        {
            languageOption = DefaultLanguageOption(),
            videoOption = DefaultVideoOption(),
            audioOption = DefaultAudioOption(),
            controlOption = DefaultControlOption(),
        };

        private static readonly Option sInvalidOption = new()
        {
            languageOption = InvalidLanguageOption(),
            videoOption = InvalidVideoOption(),
            audioOption = InvalidAudioOption(),
            controlOption = InvalidControlOption(),
        };

        public static Option DefaultOption()
        {
            return sDefaultOption.Copy();
        }

        public static LanguageOption DefaultLanguageOption()
        {
            return new LanguageOption();
        }

        public static VideoOption DefaultVideoOption()
        {
            return new VideoOption();
        }

        public static AudioOption DefaultAudioOption()
        {
            return new AudioOption();
        }

        public static ControlOption DefaultControlOption()
        {
            return new ControlOption();
        }

        public static Option InvalidOption()
        {
            return sInvalidOption.Copy();
        }

        public static LanguageOption InvalidLanguageOption()
        {
            return new LanguageOption(string.Empty);
        }

        public static VideoOption InvalidVideoOption()
        {
            return new VideoOption
            {
                screenMode = (FullScreenMode)(-1),
                width = 0,
                height = 0
            };
        }

        public static AudioOption InvalidAudioOption()
        {
            return new AudioOption
            {
                musicVolumePercent = -1,
                sfxVolumePercent = -1
            };
        }

        public static ControlOption InvalidControlOption()
        {
            return new ControlOption("a");
        }
    }
}
