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

        // 값 비교는 검증을 마친 두 설정에만 사용한다.
        internal bool HasSameValues(Option other)
        {
            return languageOption.localeCode == other.languageOption.localeCode &&
                videoOption.screenMode == other.videoOption.screenMode &&
                videoOption.width == other.videoOption.width &&
                videoOption.height == other.videoOption.height &&
                HasSameAudio(other) &&
                controlOption.bindingOverridesJson == other.controlOption.bindingOverridesJson;
        }

        internal bool HasSameAudio(Option other)
        {
            return other.audioOption != null &&
                audioOption.musicVolumePercent == other.audioOption.musicVolumePercent &&
                audioOption.sfxVolumePercent == other.audioOption.sfxVolumePercent;
        }
    }
}
