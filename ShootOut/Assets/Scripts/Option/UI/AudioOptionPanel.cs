using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShootOut.Option
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class AudioOptionPanel : MonoBehaviour
    {
        [SerializeField] private bool showInputField = true;

        private SliderInt musicSlider;
        private SliderInt sfxSlider;
        private OptionDraft draft;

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

        private void OnDisable()
        {
            StopAllCoroutines();
            musicSlider?.UnregisterValueChangedCallback(onMusicVolumeChanged);
            sfxSlider?.UnregisterValueChangedCallback(onSfxVolumeChanged);
            musicSlider = null;
            sfxSlider = null;
        }

        public OptionDraft GetDraft()
        {
            return draft;
        }

        public void Bind(OptionDraft draft)
        {
            this.draft = draft ?? throw new ArgumentNullException(nameof(draft));
            musicSlider?.SetValueWithoutNotify(draft.audioOption.musicVolumePercent);
            sfxSlider?.SetValueWithoutNotify(draft.audioOption.sfxVolumePercent);
        }

        private static void prepareSlider(SliderInt slider, bool showInputField)
        {
            slider.SetEnabled(false);
            slider.lowValue = AudioOption.MIN_VOLUME_PERCENT;
            slider.highValue = AudioOption.MAX_VOLUME_PERCENT;
            slider.showInputField = showInputField;
        }

        private IEnumerator initialize()
        {
            OptionService service = OptionManager.GetInstance().GetService();
            Task initialization = service.InitializeAsync();
            while (!initialization.IsCompleted)
            {
                yield return null;
            }

            if (!initialization.IsCompletedSuccessfully)
            {
                yield break;
            }

            Bind(draft ?? service.CreateDraft());
            musicSlider.RegisterValueChangedCallback(onMusicVolumeChanged);
            sfxSlider.RegisterValueChangedCallback(onSfxVolumeChanged);
            musicSlider.SetEnabled(true);
            sfxSlider.SetEnabled(true);
        }

        private void onMusicVolumeChanged(ChangeEvent<int> evt)
        {
            if (evt.target == musicSlider)
            {
                draft.audioOption.musicVolumePercent = evt.newValue;
            }
        }

        private void onSfxVolumeChanged(ChangeEvent<int> evt)
        {
            if (evt.target == sfxSlider)
            {
                draft.audioOption.sfxVolumePercent = evt.newValue;
            }
        }
    }
}
