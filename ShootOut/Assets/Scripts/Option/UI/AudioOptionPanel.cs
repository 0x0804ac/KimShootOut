using UnityEngine;
using UnityEngine.UIElements;

namespace ShootOut.Option
{
    public sealed class AudioOptionPanel : OptionView
    {
        [SerializeField] private bool showInputField = true;

        private SliderInt musicSlider;
        private SliderInt sfxSlider;

        private void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            musicSlider = root.Q<SliderInt>("music-volume-slider");
            sfxSlider = root.Q<SliderInt>("sfx-volume-slider");
            if (musicSlider == null || sfxSlider == null)
            {
                Debug.LogError("배경 음악 또는 효과음 볼륨 슬라이더를 찾을 수 없습니다.", this);
                return;
            }

            prepareSlider(musicSlider, showInputField);
            prepareSlider(sfxSlider, showInputField);
            StartCoroutine(initialize());
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            musicSlider?.UnregisterValueChangedCallback(onMusicVolumeChanged);
            sfxSlider?.UnregisterValueChangedCallback(onSfxVolumeChanged);
            musicSlider = null;
            sfxSlider = null;
        }

        protected override void refresh()
        {
            musicSlider.SetValueWithoutNotify(GetDraft().audioOption.musicVolumePercent);
            sfxSlider.SetValueWithoutNotify(GetDraft().audioOption.sfxVolumePercent);
        }

        private static void prepareSlider(SliderInt slider, bool showInputField)
        {
            slider.SetEnabled(false);
            slider.lowValue = AudioOption.MIN_VOLUME_PERCENT;
            slider.highValue = AudioOption.MAX_VOLUME_PERCENT;
            slider.showInputField = showInputField;
        }

        protected override void onInitialized()
        {
            refresh();
            musicSlider.RegisterValueChangedCallback(onMusicVolumeChanged);
            sfxSlider.RegisterValueChangedCallback(onSfxVolumeChanged);
            musicSlider.SetEnabled(true);
            sfxSlider.SetEnabled(true);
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
    }
}
