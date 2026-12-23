using System;

namespace ShootOut.Option
{
    public sealed class OptionDraft
    {
        private Option original;

        public LanguageOption languageOption;
        public VideoOption videoOption;
        public AudioOption audioOption;
        public ControlOption controlOption;

        internal event Action Reset;

        public OptionDraft(Option current)
        {
            if (current == null)
            {
                throw new ArgumentNullException(nameof(current));
            }

            original = current.Copy();
            Cancel();
        }

        public void ResetToDefaults()
        {
            // 초기화 이후에도 취소할 수 있으며, 마지막으로 확정된 값으로 되돌린다.
            assign(OptionDefaults.DefaultOption());
        }

        public Option ToOption()
        {
            return new Option
            {
                languageOption = languageOption == null ? null : new LanguageOption(languageOption),
                videoOption = videoOption == null ? null : new VideoOption(videoOption),
                audioOption = audioOption == null ? null : new AudioOption(audioOption),
                controlOption = controlOption == null ? null : new ControlOption(controlOption)
            };
        }

        // 실제 게임 적용은 서비스가 담당한다.
        public void Apply()
        {
            original = ToOption();
        }

        public void Cancel()
        {
            assign(original.Copy());
        }

        // 적용 중에 편집본이 바뀌어도 서비스가 확정한 값을 기준으로 삼는다.
        internal void AcceptApplied(Option applied)
        {
            original = applied.Copy();
        }

        private void assign(Option owned)
        {
            languageOption = owned.languageOption;
            videoOption = owned.videoOption;
            audioOption = owned.audioOption;
            controlOption = owned.controlOption;
            Reset?.Invoke();
        }
    }
}
