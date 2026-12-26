using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;

namespace ShootOut.Option
{
    public sealed class OptionManager
    {
        private const string AUDIO_MIXER = "MainMixer";

        public static OptionManager sInstance;

        private readonly OptionService service;

        private OptionManager()
        {
            InputActionAsset actions = InputSystem.actions;
            if (actions == null)
            {
                throw new InvalidOperationException("프로젝트 전역 Input Actions가 필요합니다.");
            }

            LanguageOptionValidator language = new();
            VideoOptionValidator video = new();
            AudioOptionValidator audio = new();
            ControlOptionValidator control = new();
            OptionValidator validator = new(language, video, audio, control);

            AudioMixer mixer = Resources.Load<AudioMixer>(AUDIO_MIXER);
            if (mixer == null)
            {
                throw new InvalidOperationException($"오디오 믹서 {AUDIO_MIXER}를 불러오지 못했습니다.");
            }

            OptionApplier applier = new(
                validator,
                new LanguageOptionApplier(language),
                new VideoOptionApplier(video),
                new AudioOptionApplier(audio, mixer),
                new ControlOptionApplier(control, actions));

            service = new OptionService(validator, applier, new JsonOptionStore(validator));
        }

        public static OptionManager GetInstance()
        {
            return sInstance ??= new OptionManager();
        }

        public Task InitializeAsync()
        {
            return service.InitializeAsync();
        }

        public OptionService GetService()
        {
            return service;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void clearInstance()
        {
            // 에디터에서 Domain Reload를 꺼도 이전 실행의 객체를 재사용하지 않는다.
            sInstance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static async void initializeOnLoadAsync()
        {
            try
            {
                await GetInstance().InitializeAsync();
            }
            catch (OperationCanceledException) when (Application.exitCancellationToken.IsCancellationRequested)
            {
                // 종료 중 대기를 취소했다.
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }
    }
}
