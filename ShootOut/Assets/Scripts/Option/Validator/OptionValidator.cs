namespace ShootOut.Option
{
    public sealed class OptionValidator
    {
        private readonly LanguageOptionValidator languageOptionValidator;
        private readonly VideoOptionValidator videoOptionValidator;
        private readonly AudioOptionValidator audioOptionValidator;
        private readonly ControlOptionValidator controlOptionValidator;

        public OptionValidator()
        {
            languageOptionValidator = new LanguageOptionValidator();
            videoOptionValidator = new VideoOptionValidator();
            audioOptionValidator = new AudioOptionValidator();
            controlOptionValidator = new ControlOptionValidator();
        }

        public LanguageOptionValidator GetLanguageOptionValidator()
        {
            return languageOptionValidator;
        }

        public VideoOptionValidator GetVideoOptionValidator()
        {
            return videoOptionValidator;
        }

        public AudioOptionValidator GetAudioOptionValidator()
        {
            return audioOptionValidator;
        }

        public ControlOptionValidator GetControlOptionValidator()
        {
            return controlOptionValidator;
        }

        public bool IsValidOption(Option option)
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
                if (!IsValidOption(o))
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

        public Option RepairOption(Option option)
        {
            if (option == null)
            {
                return OptionDefaults.DefaultOption();
            }

            RepairLanguageOption(option);
            RepairVideoOption(option);
            RepairAudioOption(option);
            RepairControlOption(option);

            return option;
        }

        public Option RepairLanguageOption(Option option)
        {
            option.languageOption = option.languageOption == null ?
                OptionDefaults.DefaultLanguageOption() :
                languageOptionValidator.Repair(option.languageOption);

            return option;
        }

        public Option RepairVideoOption(Option option)
        {
            option.videoOption = option.videoOption == null ?
                OptionDefaults.DefaultVideoOption() :
                videoOptionValidator.Repair(option.videoOption);

            return option;
        }

        public Option RepairAudioOption(Option option)
        {
            option.audioOption = option.audioOption == null ?
                OptionDefaults.DefaultAudioOption() :
                audioOptionValidator.Repair(option.audioOption);

            return option;
        }

        public Option RepairControlOption(Option option)
        {
            option.controlOption = option.controlOption == null ?
                OptionDefaults.DefaultControlOption() :
                controlOptionValidator.Repair(option.controlOption);

            return option;
        }
    }
}
