using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShootOut.Option
{
    public static class OptionDefaults
    {
        private static ControlOption sDefaultControlOption;

        public static Option DefaultOption()
        {
            return new Option
            {
                languageOption = DefaultLanguageOption(),
                videoOption = DefaultVideoOption(),
                audioOption = DefaultAudioOption(),
                controlOption = DefaultControlOption()
            };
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
            sDefaultControlOption ??= createDefaultControlOption();

            return new ControlOption(sDefaultControlOption);
        }

        public static Option InvalidOption()
        {
            return new Option
            {
                languageOption = InvalidLanguageOption(),
                videoOption = InvalidVideoOption(),
                audioOption = InvalidAudioOption(),
                controlOption = InvalidControlOption()
            };
        }

        public static LanguageOption InvalidLanguageOption()
        {
            return new LanguageOption(string.Empty);
        }

        public static VideoOption InvalidVideoOption()
        {
            return new VideoOption((FullScreenMode)(-1), 0, 0);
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
            return new ControlOption();
        }

        private static ControlOption createDefaultControlOption()
        {
            InputActionAsset inputActions = InputSystem.actions;

            if (inputActions == null)
            {
                throw new InvalidOperationException(
                    "프로젝트 전역 Input Actions가 필요합니다.");
            }

            List<ControlBinding> bindings = new();

            foreach (InputActionMap map in inputActions.actionMaps)
            {
                foreach (InputBinding binding in map.bindings)
                {
                    if (binding.isComposite)
                    {
                        continue;
                    }

                    bindings.Add(new ControlBinding(
                        binding.id.ToString("D"),
                        $"{map.name}/{binding.action}",
                        binding.path,
                        true));
                }
            }

            return new ControlOption
            {
                bindings = bindings.ToArray()
            };
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void clearCache()
        {
            sDefaultControlOption = null;
        }
    }
}
