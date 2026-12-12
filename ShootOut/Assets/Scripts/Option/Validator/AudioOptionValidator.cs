namespace ShootOut.Option
{
    public sealed class AudioOptionValidator : IOptionValidator<AudioOption>
    {
        public bool IsValid(AudioOption option)
        {
            if (option == null)
            {
                return false;
            }

            return IsValidVolume(option.musicVolumePercent) &&
                IsValidVolume(option.sfxVolumePercent);
        }

        public AudioOption Repair(AudioOption option)
        {
            if (!IsValid(option))
            {
                if (option == null)
                {
                    return OptionDefaults.DefaultAudioOption();
                }

                if (!IsValidVolume(option.musicVolumePercent))
                {
                    option.musicVolumePercent = AudioOption.MAX_VOLUME_PERCENT;
                }
                if (!IsValidVolume(option.sfxVolumePercent))
                {
                    option.sfxVolumePercent = AudioOption.MAX_VOLUME_PERCENT;
                }
            }

            return option;
        }

        public bool IsValidVolume(int percent)
        {
            return percent >= AudioOption.MIN_VOLUME_PERCENT &&
                percent <= AudioOption.MAX_VOLUME_PERCENT;
        }
    }
}
