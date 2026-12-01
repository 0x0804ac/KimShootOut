using UnityEngine;
using UnityEngine.Audio;

namespace ShootOut.Option
{
    public sealed class AudioOptionModule : IOptionModule
    {
        private const string PARAMETER_MUSIC = "MusicVolume";
        private const string PARAMETER_SFX = "SFXVolume";
        private const float MIN_VOLUME = 0f;
        private const float MAX_VOLUME = 1f;

        private readonly AudioMixer audioMixer;

        public AudioOptionModule(AudioMixer audioMixer)
        {
            /*
            if (audioMixer == null)
            {
                throw new System.ArgumentNullException(nameof(audioMixer));
            }
            */
            this.audioMixer = audioMixer;
        }

        public bool Validate(OptionData data)
        {
            return data.audio != null &&
                   data.audio.musicVolume >= MIN_VOLUME &&
                   data.audio.musicVolume <= MAX_VOLUME &&
                   data.audio.sfxVolume >= MIN_VOLUME &&
                   data.audio.sfxVolume <= MAX_VOLUME;
        }

        public void Apply(OptionData data)
        {
            setVolume(PARAMETER_MUSIC, data.audio.musicVolume);
            setVolume(PARAMETER_SFX, data.audio.sfxVolume);
        }

        public void ApplyDefault(OptionData data)
        {
            data.audio.musicVolume = MAX_VOLUME;
            data.audio.sfxVolume = MAX_VOLUME;
            Apply(data);
        }

        private void setVolume(string parameter, float volume)
        {
            if (audioMixer == null)
            {
                Debug.LogWarning("Unable to set volume because AudioMixer is null.");
                return;
            }

            volume = Mathf.Clamp01(volume);
            float decibel = volume <= 0.0001f ? -80f : Mathf.Log10(volume) * 20f;

            audioMixer.SetFloat(parameter, decibel);
        }
    }
}
