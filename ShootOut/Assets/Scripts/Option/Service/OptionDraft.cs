namespace ShootOut.Option
{
    public sealed class OptionDraft
    {
        public LanguageOption languageOption;
        public VideoOption videoOption;
        public AudioOption audioOption;
        public ControlOption controlOption;

        public OptionDraft(Option current)
        {
            languageOption = new LanguageOption(current.languageOption);
            videoOption = new VideoOption(current.videoOption);
            audioOption = new AudioOption(current.audioOption);
            controlOption = new ControlOption(current.controlOption);
        }
    }
}
