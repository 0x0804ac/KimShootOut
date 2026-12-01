using System;

namespace ShootOut.Option
{
    [Serializable]
    public sealed class AudioOption
    {
        public float musicVolume;
        public float sfxVolume;

        public AudioOption(float musicVolume = 1f, float sfxVolume = 1f)
        {
            this.musicVolume = musicVolume;
            this.sfxVolume = sfxVolume;
        }
    }
}
