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
            /*
            // 메모
            현재 프로젝트의 Assets 아래에는 .mixer 파일이 없습니다. 다음과 같이 준비하면 됩니다.
            1. Project 창에서 Assets/Audio/Resources 폴더를 만들고, 그 안에 MainMixer라는 Audio Mixer를 생성합니다.
            2. 믹서에 Music과 SFX 그룹을 만들고, 각 그룹의 Volume을 우클릭해 Expose … to script를 선택합니다.
            3. 믹서의 Exposed Parameters에서 이름을 각각 MusicVolume, SFXVolume으로 지정합니다. 현재 AudioOptionApplier가 사용하는 이름입니다.
            4. 음악과 효과음을 재생하는 각 AudioSource의 Output에 해당 믹서 그룹을 연결합니다.
            그러면 OptionManager에서 다음과 같이 가져올 수 있습니다. 경로는 Resources 폴더를 기준으로 하며 .mixer 확장자는 생략합니다.
            */
            InputActionAsset actions = InputSystem.actions;
            if (actions == null)
            {
                throw new InvalidOperationException("프로젝트 전역 Input Actions가 필요합니다.");
            }

            LanguageOptionValidator language = new();
            VideoOptionValidator video = new();
            AudioOptionValidator audio = new();
            ControlOptionValidator control = new(actions);
            OptionValidator validator = new(language, video, audio, control);

            AudioMixer mixer = Resources.Load<AudioMixer>(AUDIO_MIXER);
            AudioOptionApplier audioApplier = null;
            if (mixer != null)
            {
                audioApplier = new AudioOptionApplier(audio, mixer);
            }
            else
            {
                Debug.LogWarning("오디오 믹서가 없으므로 오디오 옵션은 보존하고 나머지 옵션을 적용합니다.");
            }

            OptionApplier applier = new(
                validator,
                new LanguageOptionApplier(language),
                new VideoOptionApplier(video),
                audioApplier,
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
            // 에디터에서 도메인 재로드를 꺼도 이전 실행의 구독자와 상태를 재사용하지 않는다.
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
