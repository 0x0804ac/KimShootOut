using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShootOut.Option
{
    public enum EDisplayMode
    {
        ExclusiveFullscreen,
        Borderless,
        Windowed
    }

    [Serializable]
    public struct ScreenResolution
    {
        public int width;
        public int height;

        public ScreenResolution(int width, int height)
        {
            /*
            if (width <= 0 || height <= 0)
            {
                throw new ArgumentException($"Invalid width or height: {width}, {height}");
            }
            */
            this.width = width;
            this.height = height;
        }

        public override string ToString()
        {
            return $"{width} × {height}";
        }
    }

    [Serializable]
    public struct FullscreenResolution
    {
        public ScreenResolution size;
        public uint numerator;
        public uint denominator;

        public double GetHertz()
        {
            return denominator == 0 ? 0 : (double)numerator / denominator;
        }

        public override string ToString()
        {
            return $"{size} · {GetHertz():0.##} Hz";
        }
    }

    [Serializable]
    public sealed class VideoOptionData
    {
        public EDisplayMode displayMode;
        public ScreenResolution windowedResolution;
        public FullscreenResolution fullscreenResolution;
    }

    [Serializable]
    public sealed class ControlsBindingData
    {
        public string actionId;
        public string bindingId;
        public string controlPath;
    }

    [Serializable]
    public sealed class LanguageOptionData
    {
        public string localeCode = OptionConstants.LOCALE_CODE_KOREAN;
    }

    [Serializable]
    public sealed class AudioOptionData
    {
        public int musicVolumePercent = OptionConstants.OPTION_SLIDER_MAX;
        public int soundEffectVolumePercent = OptionConstants.OPTION_SLIDER_MAX;
    }

    [Serializable]
    public sealed class ControlsOptionData
    {
        public List<ControlsBindingData> controlsBindings = new List<ControlsBindingData>();
    }

    [Serializable]
    public sealed class AccessibilityOptionData
    {
        public int screenShakePercent = OptionConstants.OPTION_SLIDER_MAX;
    }

    // 직렬화 및 편집용 DTO. 서비스는 복사본만 제공해 확정값이 직접 수정되는 것을 막는다.
    [Serializable]
    public sealed class OptionData
    {
        public const int SCHEMA_VERSION = 1;

        public int schemaVersion = SCHEMA_VERSION;
        public LanguageOptionData language = new LanguageOptionData();
        public VideoOptionData video = new VideoOptionData();
        public AudioOptionData audio = new AudioOptionData();
        public ControlsOptionData controls = new ControlsOptionData();
        public AccessibilityOptionData accessibility = new AccessibilityOptionData();

        public OptionData Copy()
        {
            return JsonUtility.FromJson<OptionData>(JsonUtility.ToJson(this));
        }
    }
}
