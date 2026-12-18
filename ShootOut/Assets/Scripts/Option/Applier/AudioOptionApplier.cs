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

            return trySetVolume(PARAMETER_MUSIC, oldMusic, option.musicVolumePercent, ref changed) &&
                trySetVolume(PARAMETER_SFX, oldSfx, option.sfxVolumePercent, ref changed);
        }

        private bool trySetVolume(string parameter, float previous, int percent, ref bool changed)
        {
            float target = toDecibel(percent);
            if (Mathf.Approximately(previous, target))
            {
                return true;
            }

            if (!audioMixer.SetFloat(parameter, target))
            {
                return false;
            }

            changed = true;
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
