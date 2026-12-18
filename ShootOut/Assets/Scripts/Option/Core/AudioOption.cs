using System;

namespace ShootOut.Option
{
    [Serializable]
    public sealed class AudioOption : IOption
    {
        public const int MIN_VOLUME_PERCENT = 0;
        public const int MAX_VOLUME_PERCENT = 100;

        public int musicVolumePercent;
        public int sfxVolumePercent;

        public AudioOption()
        {
            musicVolumePercent = MAX_VOLUME_PERCENT;
            sfxVolumePercent = MAX_VOLUME_PERCENT;
        }

        public AudioOption(AudioOption original)
        {
            musicVolumePercent = original.musicVolumePercent;
            sfxVolumePercent = original.sfxVolumePercent;
        }

        public AudioOption(int musicVolumePercent, int sfxVolumePercent)
        {
            this.musicVolumePercent = musicVolumePercent;
            this.sfxVolumePercent = sfxVolumePercent;
        }

        internal bool ValueEquals(AudioOption other)
        {
            return other != null &&
                musicVolumePercent == other.musicVolumePercent &&
                sfxVolumePercent == other.sfxVolumePercent;
        }
    }
}
