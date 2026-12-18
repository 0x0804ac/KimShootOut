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
            original = OptionDefaults.DefaultOption();
            Cancel();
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

        public void Apply()
        {
            original.languageOption = languageOption;
            original.videoOption = videoOption;
            original.audioOption = audioOption;
            original.controlOption = controlOption;
        }

        public void Cancel()
        {
            assign(original);
        }

        private void assign(Option owned)
        {
            languageOption = owned.languageOption;
            videoOption = owned.videoOption;
            audioOption = owned.audioOption;
            controlOption = owned.controlOption;
        }
    }
}
