namespace ShootOut.Option
{
    public sealed class OptionValidator
    {
        private readonly LanguageOptionValidator languageOptionValidator;
        private readonly VideoOptionValidator videoOptionValidator;
        private readonly AudioOptionValidator audioOptionValidator;
        private readonly ControlOptionValidator controlOptionValidator;

        public OptionValidator(
            LanguageOptionValidator languageOptionValidator,
            VideoOptionValidator videoOptionValidator,
            AudioOptionValidator audioOptionValidator,
            ControlOptionValidator controlOptionValidator)
        {
            this.languageOptionValidator = languageOptionValidator;
            this.videoOptionValidator = videoOptionValidator;
            this.audioOptionValidator = audioOptionValidator;
            this.controlOptionValidator = controlOptionValidator;
        }

        public bool IsValid(Option option)
        {
            if (option == null)
            {
                return false;
            }

            return IsValidLanguageOption(option.languageOption) &&
                IsValidVideoOption(option.videoOption) &&
                IsValidAudioOption(option.audioOption) &&
                IsValidControlOption(option.controlOption);
            /*
            // 메모
            foreach (IOption o in option)
            {
                if (!IsValid(o))
                {
                    return false;
                }
            }

            return true;
            */
        }

        public bool IsValidLanguageOption(LanguageOption option)
        {
            return languageOptionValidator.IsValid(option);
        }

        public bool IsValidVideoOption(VideoOption option)
        {
            return videoOptionValidator.IsValid(option);
        }

        public bool IsValidAudioOption(AudioOption option)
        {
            return audioOptionValidator.IsValid(option);
        }

        public bool IsValidControlOption(ControlOption option)
        {
            return controlOptionValidator.IsValid(option);
        }

        public Option Repair(Option option)
        {
            if (option == null)
            {
                return OptionDefaults.DefaultOption();
            }

            option.languageOption =
                languageOptionValidator.Repair(option.languageOption);

            option.videoOption =
                videoOptionValidator.Repair(option.videoOption);

            option.audioOption =
                audioOptionValidator.Repair(option.audioOption);

            option.controlOption =
                controlOptionValidator.Repair(option.controlOption);

            return option;
        }
    }
}
