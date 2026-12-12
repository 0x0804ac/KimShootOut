using UnityEngine;
using UnityEngine.Audio;

namespace ShootOut.Option
{
    public sealed class AudioOptionApplier : IOptionApplier<AudioOption>
    {
        private const string PARAMETER_MUSIC = "MusicVolume";
        private const string PARAMETER_SFX = "SFXVolume";
        private const float MUTE = -80f;

        private readonly AudioOptionValidator validator;
        private readonly AudioMixer audioMixer;

        public AudioOptionApplier(AudioOptionValidator validator, AudioMixer audioMixer)
        {
            if (validator == null)
            {
                throw new System.ArgumentNullException(nameof(validator));
            }

            if (audioMixer == null)
            {
                throw new System.ArgumentNullException(nameof(audioMixer));
            }

            this.validator = validator;
            this.audioMixer = audioMixer;
        }

        public bool TryApply(AudioOption option, out bool changed)
        {
            changed = false;

            if (!validator.IsValid(option))
            {
                return false;
            }

            applyVolume(option, out changed);
            changed = true;
            return true;
        }

        private bool applyVolume(AudioOption option, out bool changed)
        {
            changed = false;
            if (audioMixer.GetFloat(PARAMETER_MUSIC, out float musicVolume) &&
                audioMixer.GetFloat(PARAMETER_SFX, out float sfxVolume))
            {
                bool musicVolumeChanged = !isEqualVolume(musicVolume, option.musicVolumePercent, out float newMusicVolume);
                bool sfxVolumeChanged = !isEqualVolume(sfxVolume, option.sfxVolumePercent, out float newSfxVolume);
                changed = musicVolumeChanged || sfxVolumeChanged;

                if (!changed)
                {
                    return true;
                }

                return audioMixer.SetFloat(PARAMETER_MUSIC, newMusicVolume) &&
                    audioMixer.SetFloat(PARAMETER_SFX, newSfxVolume);
            }

            return false;
        }

        private bool isEqualVolume(float currentVolume, int newPercent, out float newVolume)
        {
            newVolume = toDecibel(newPercent);
            return Mathf.Approximately(currentVolume, newVolume);
        }

        private float toDecibel(int volume)
        {
            if (!validator.IsValidVolume(volume))
            {
                return MUTE;
            }

            return volume == AudioOption.MIN_VOLUME_PERCENT ? MUTE : 20f * Mathf.Log10(volume / 100f);
        }
    }
}
