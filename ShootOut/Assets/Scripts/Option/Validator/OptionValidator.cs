using System;
using System.Collections.Generic;
using UnityEngine.Localization;

namespace ShootOut.Option
{
    public sealed class OptionValidator
    {
        /*
        하위 검증기(LanguageOptionValidator, VideoOptionValidator, ...) 작성 원칙
        1. IsValid()는 객체 전체의 유효성을 검사한다.
        2. Repair()는 객체가 null이면 기본 객체를 생성한다.
        3. Repair()는 기존 객체가 존재하면 유효하지 않은 필드만 복구한다.
        4. 검증과 복구는 동일한 필드 검증 규칙을 공유한다.
        5. 단순 유효성 검사는 isValid...()로 명명한다.
        6. 검증과 동시에 적용에 필요한 데이터를 얻는 메서드는 tryResolve...()로 명명한다.
        7. 별도의 복구 알고리즘이 필요한 경우 repair...()로 분리한다.
        8. 서로 의존하는 필드는 하나의 검증 단위로 취급한다.
        */
        private readonly LanguageOptionValidator languageOptionValidator;
        private readonly VideoOptionValidator videoOptionValidator;
        private readonly AudioOptionValidator audioOptionValidator;
        private readonly ControlOptionValidator controlOptionValidator;

        public OptionValidator(
            LanguageOptionValidator languageOptionValidator,
            VideoOptionValidator videoOptionValidator,
            AudioOptionValidator audioOptionValidator,
            ControlOptionValidator controlOptionValidator)
        {
            this.languageOptionValidator = languageOptionValidator
                ?? throw new ArgumentNullException(nameof(languageOptionValidator));
            this.videoOptionValidator = videoOptionValidator
                ?? throw new ArgumentNullException(nameof(videoOptionValidator));
            this.audioOptionValidator = audioOptionValidator
                ?? throw new ArgumentNullException(nameof(audioOptionValidator));
            this.controlOptionValidator = controlOptionValidator
                ?? throw new ArgumentNullException(nameof(controlOptionValidator));
        }

        public bool IsValid(Option option)
        {
            return TryResolve(option, out _, out _);
        }

        // 전체 검증이 끝나기 전에는 적용기를 실행하지 않는다.
        internal bool TryResolve(Option option, out Locale locale, out Dictionary<Guid, string> paths)
        {
            locale = null;
            paths = null;
            return option != null &&
                IsValidAudioOption(option.audioOption) && // 왜 TryResolve가 없는가?
                IsValidVideoOption(option.videoOption) && // 필요한 데이터가 이미 audioOption/videoOption에 존재하기 때문
                languageOptionValidator.TryResolve(option.languageOption, out locale) &&
                controlOptionValidator.TryResolve(option.controlOption, out paths);
        }

        public bool IsValidLanguageOption(LanguageOption option)
        {
            return languageOptionValidator.IsValid(option);
        }

        public bool IsValidVideoOption(VideoOption option)
        {
            return videoOptionValidator.IsValid(option);
        }

        public bool IsValidAudioOption(AudioOption option)
        {
            return audioOptionValidator.IsValid(option);
        }

        public bool IsValidControlOption(ControlOption option)
        {
            return controlOptionValidator.IsValid(option);
        }

        public Option Repair(Option option)
        {
            if (option == null)
            {
                return OptionDefaults.DefaultOption();
            }

            option.languageOption =
                languageOptionValidator.Repair(option.languageOption);

            option.videoOption =
                videoOptionValidator.Repair(option.videoOption);

            option.audioOption =
                audioOptionValidator.Repair(option.audioOption);

            option.controlOption =
                controlOptionValidator.Repair(option.controlOption);

            return option;
        }
    }
}
