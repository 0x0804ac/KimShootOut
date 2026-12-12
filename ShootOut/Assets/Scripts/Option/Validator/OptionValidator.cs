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

        public bool IsValidOption(IOption option)
        {
            if (option == null)
            {
                return false;
            }

            if (option is LanguageOption languageOption)
            {
                return IsValidLanguageOption(languageOption);
            }
            else if (option is VideoOption videoOption)
            {
                return IsValidVideoOption(videoOption);
            }
            else if (option is AudioOption audioOption)
            {
                return IsValidAudioOption(audioOption);
            }
            else if (option is ControlOption controlOption)
            {
                return IsValidControlOption(controlOption);
            }
            else
            {
                return false;
            }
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
    }
}
