using UnityEngine;
using UnityEngine.UIElements;

namespace ShootOut.Option
{
    public sealed class AudioOptionPanel : OptionView
    {
        private const string MUSIC_SLIDER = "music-volume-slider";
        private const string SFX_SLIDER = "sfx-volume-slider";

        [SerializeField] private bool showInputField = true;

        private SliderInt musicSlider;
        private SliderInt sfxSlider;

        protected override bool tryGetUIElements(VisualElement root)
        {
            musicSlider = root?.Q<SliderInt>(MUSIC_SLIDER);
            sfxSlider = root?.Q<SliderInt>(SFX_SLIDER);
            if (musicSlider == null || sfxSlider == null)
            {
                Debug.LogError($"{MUSIC_SLIDER} 또는 {SFX_SLIDER}가 없습니다.", this);
                return false;
            }

            return true;
        }

        protected override void initializeUI()
        {
            prepareSlider(musicSlider, showInputField);
            prepareSlider(sfxSlider, showInputField);

            refresh();
        }

        protected override void registerUIEvents()
        {
            musicSlider.RegisterValueChangedCallback(onMusicVolumeChanged);
            sfxSlider.RegisterValueChangedCallback(onSfxVolumeChanged);

            musicSlider.SetEnabled(true);
            sfxSlider.SetEnabled(true);
        }

        protected override void unregisterUIEvents()
        {
            musicSlider?.UnregisterValueChangedCallback(onMusicVolumeChanged);
            sfxSlider?.UnregisterValueChangedCallback(onSfxVolumeChanged);
        }

        protected override void clearUIElements()
        {
            musicSlider = null;
            sfxSlider = null;
        }

        protected override void refresh()
        {
            musicSlider.SetValueWithoutNotify(
                GetDraft().audioOption.musicVolumePercent);
            sfxSlider.SetValueWithoutNotify(
                GetDraft().audioOption.sfxVolumePercent);
        }

        private void onMusicVolumeChanged(ChangeEvent<int> evt)
        {
            if (evt.target == musicSlider)
            {
                GetDraft().audioOption.musicVolumePercent = evt.newValue;
            }
        }

        private void onSfxVolumeChanged(ChangeEvent<int> evt)
        {
            if (evt.target == sfxSlider)
            {
                GetDraft().audioOption.sfxVolumePercent = evt.newValue;
            }
        }

        private static void prepareSlider(SliderInt slider, bool showInputField)
        {
            slider.SetEnabled(false);
            slider.lowValue = AudioOption.MIN_VOLUME_PERCENT;
            slider.highValue = AudioOption.MAX_VOLUME_PERCENT;
            slider.showInputField = showInputField;
        }
    }
}
