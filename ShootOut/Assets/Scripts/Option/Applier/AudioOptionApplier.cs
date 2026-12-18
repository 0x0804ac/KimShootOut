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

            return TryApplyValidated(option, out changed);
        }

        internal bool TryApplyValidated(AudioOption option, out bool changed)
        {
            changed = false;
            if (!audioMixer.GetFloat(PARAMETER_MUSIC, out float oldMusic) ||
                !audioMixer.GetFloat(PARAMETER_SFX, out float oldSfx))
            {
                return false;
            }

            float music = toDecibel(option.musicVolumePercent);
            float sfx = toDecibel(option.sfxVolumePercent);
            if (!Mathf.Approximately(oldMusic, music))
            {
                if (!audioMixer.SetFloat(PARAMETER_MUSIC, music))
                {
                    return false;
                }

                changed = true;
            }

            if (!Mathf.Approximately(oldSfx, sfx))
            {
                if (!audioMixer.SetFloat(PARAMETER_SFX, sfx))
                {
                    return false;
                }

                changed = true;
            }

            return true;
        }

        private static float toDecibel(int percent)
        {
            return percent == AudioOption.MIN_VOLUME_PERCENT
                ? MUTE
                : 20f * Mathf.Log10((float)percent / AudioOption.MAX_VOLUME_PERCENT);
        }
    }
}
