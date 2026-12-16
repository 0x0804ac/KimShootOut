using System;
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

        public AudioOptionApplier(
            AudioOptionValidator validator,
            AudioMixer audioMixer)
        {
            this.validator = validator
                ?? throw new ArgumentNullException(nameof(validator));

            if (audioMixer == null)
            {
                throw new ArgumentNullException(nameof(audioMixer));
            }

            this.audioMixer = audioMixer;
        }

        public bool TryApply(AudioOption option, out bool changed)
        {
            changed = false;

            if (!validator.IsValid(option))
            {
                return false;
            }

            return applyVolume(option, out changed);
        }

        private bool applyVolume(AudioOption option, out bool changed)
        {
            changed = false;

            if (!audioMixer.GetFloat(PARAMETER_MUSIC, out float musicVolume) ||
                !audioMixer.GetFloat(PARAMETER_SFX, out float sfxVolume))
            {
                return false;
            }

            bool musicChanged = !isEqualVolume(
                musicVolume,
                option.musicVolumePercent,
                out float newMusicVolume);

            bool sfxChanged = !isEqualVolume(
                sfxVolume,
                option.sfxVolumePercent,
                out float newSfxVolume);

            bool succeeded = true;

            if (musicChanged)
            {
                if (audioMixer.SetFloat(
                    PARAMETER_MUSIC, newMusicVolume)) //AudioMixer.SetFloat()는 Start() 또는 그 이후에 호출해야 함
                {
                    changed = true;
                }
                else
                {
                    succeeded = false;
                }
            }

            if (sfxChanged)
            {
                if (audioMixer.SetFloat(
                    PARAMETER_SFX, newSfxVolume)) //AudioMixer.SetFloat()는 Start() 또는 그 이후에 호출해야 함
                {
                    changed = true;
                }
                else
                {
                    succeeded = false;
                }
            }

            return succeeded;
        }

        private bool isEqualVolume(
            float currentVolume,
            int newPercent,
            out float newVolume)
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
