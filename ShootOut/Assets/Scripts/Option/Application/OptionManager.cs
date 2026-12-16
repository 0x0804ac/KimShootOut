using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;

namespace ShootOut.Option
{
    public sealed class OptionManager
    {
        public static OptionManager instance;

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
            AudioMixer mixer = Resources.Load<AudioMixer>("MainMixer");
            if (mixer == null)
            {
                throw new InvalidOperationException("MainMixer를 불러오지 못했습니다.");
            }

            InputActionAsset inputActions = InputSystem.actions;
            if (inputActions == null)
            {
                throw new InvalidOperationException("프로젝트 공용 입력 액션이 설정되지 않았습니다.");
            }

            LanguageOptionValidator languageOptionValidator = new();
            VideoOptionValidator videoOptionValidator = new();
            AudioOptionValidator audioOptionValidator = new();
            ControlOptionValidator controlOptionValidator = new();
            OptionValidator validator =
                new(languageOptionValidator, videoOptionValidator, audioOptionValidator, controlOptionValidator);

            LanguageOptionApplier languageOptionApplier = new(languageOptionValidator);
            VideoOptionApplier videoOptionApplier = new(videoOptionValidator);
            AudioOptionApplier audioOptionApplier = new(audioOptionValidator, mixer);
            ControlOptionApplier controlOptionApplier = new(controlOptionValidator, inputActions);
            OptionApplier applier =
                new(validator, languageOptionApplier, videoOptionApplier, audioOptionApplier, controlOptionApplier);

            IOptionStore store = new JsonOptionStore(validator);
            service = new(validator, applier, store);
        }

        public static OptionManager GetInstance()
        {
            return instance;
        }

        public Task InitializeAsync()
        {
            return service.InitializeAsync();
        }

        public OptionService GetService()
        {
            return service;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void createInstance()
        {
            instance = new OptionManager();
        }
    }
}
