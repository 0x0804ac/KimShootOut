using System;

namespace ShootOut.Option
{
    [Serializable]
    public sealed class Option
    {
        public const int VERSION = 1;

        public LanguageOption languageOption;
        public VideoOption videoOption;
        public AudioOption audioOption;
        public ControlOption controlOption;

        // 검증 전의 데이터도 복사할 수 있게 누락된 항목은 그대로 둔다.
        public Option Copy()
        {
            return new Option
            {
                languageOption = languageOption == null ? null : new LanguageOption(languageOption),
                videoOption = videoOption == null ? null : new VideoOption(videoOption),
                audioOption = audioOption == null ? null : new AudioOption(audioOption),
                controlOption = controlOption == null ? null : new ControlOption(controlOption)
            };
        }

        internal bool ValueEquals(Option other)
        {
            return other != null && ValueEquals(
                other.languageOption, other.videoOption, other.audioOption, other.controlOption);
        }

        internal bool ValueEquals(
            LanguageOption language,
            VideoOption video,
            AudioOption audio,
            ControlOption control)
        {
            return languageOption.ValueEquals(language) &&
                videoOption.ValueEquals(video) &&
                audioOption.ValueEquals(audio) &&
                controlOption.ValueEquals(control);
        }
    }
}
