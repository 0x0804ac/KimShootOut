using System;
using UnityEngine;

namespace ShootOut.Preferences
{
    public enum EAudioChannel
    {
        SoundEffect,
        Music
    }

    // 각 음원의 원래 믹싱 레벨에 해당 채널의 사용자 음량을 곱한다.
    [RequireComponent(typeof(AudioSource))]
    public sealed class PreferencesAudioSource : MonoBehaviour
    {
        [SerializeField] private EAudioChannel channel;

        private AudioSource source;
        private PreferencesService service;
        private float baseVolume;
        private int activation;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            baseVolume = source.volume;
            source.volume = 0f; // 저장된 음량을 읽기 전에 Play On Awake 음원이 원래 크기로 재생되는 것을 방지한다.
        }

        private async void OnEnable()
        {
            int generation = ++activation;
            try
            {
                PreferencesService ready = await PreferencesBootstrap.WhenReadyAsync();
                if (this == null || generation != activation)
                {
                    return;
                }

                service = ready;
                service.Changed += updateVolume;
                updateVolume();
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }

        private void OnDisable()
        {
            activation++;
            if (service != null)
            {
                service.Changed -= updateVolume;
                service = null;
            }
        }

        private void updateVolume()
        {
            source.volume = baseVolume * service.GetVolume(channel) / 100f;
        }
    }
}
