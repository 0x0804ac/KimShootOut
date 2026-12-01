using System;

namespace ShootOut.Option
{
    [Serializable]
    public sealed class OptionData
    {
        public int version = 1;

        public LanguageOption language;
        public VideoOption video;
        public AudioOption audio;
        public ControlOption control;
        public AccessibilityOption accessibility;

        public OptionData(
            LanguageOption language,
            VideoOption video,
            AudioOption audio,
            ControlOption control,
            AccessibilityOption accessibility)
        {
            this.language = language;
            this.video = video;
            this.audio = audio;
            this.control = control;
            this.accessibility = accessibility;
        }
    }
}
