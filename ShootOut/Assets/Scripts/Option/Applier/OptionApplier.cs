using System;
using System.Collections.Generic;
using UnityEngine.Localization;

namespace ShootOut.Option
{
    public sealed class OptionApplier
    {
        private readonly OptionValidator validator;

        private readonly LanguageOptionApplier languageOptionApplier;
        private readonly VideoOptionApplier videoOptionApplier;
        private readonly AudioOptionApplier audioOptionApplier;
        private readonly ControlOptionApplier controlOptionApplier;

        // 미리보기에서는 해당 항목의 검증과 적용만 실행한다.
        internal IOptionApplier<LanguageOption> Language => languageOptionApplier;
        internal IOptionApplier<AudioOption> Audio => audioOptionApplier;

        public OptionApplier(
            OptionValidator validator,
            LanguageOptionApplier languageOptionApplier,
            VideoOptionApplier videoOptionApplier,
            AudioOptionApplier audioOptionApplier,
            ControlOptionApplier controlOptionApplier)
        {
            this.validator = validator
                ?? throw new ArgumentNullException(nameof(validator));
            this.languageOptionApplier = languageOptionApplier
                ?? throw new ArgumentNullException(nameof(languageOptionApplier));
            this.videoOptionApplier = videoOptionApplier
                ?? throw new ArgumentNullException(nameof(videoOptionApplier));
            this.audioOptionApplier = audioOptionApplier
                ?? throw new ArgumentNullException(nameof(audioOptionApplier));
            this.controlOptionApplier = controlOptionApplier
                ?? throw new ArgumentNullException(nameof(controlOptionApplier));
        }

        public OptionApplyResult Apply(Option option)
        {
            if (!validator.TryResolve(option, out Locale locale, out Dictionary<Guid, string> paths))
            {
                return OptionApplyResult.Invalid();
            }

            EOptionCategory changed = EOptionCategory.None;

            // 믹서 오류가 나면 오디오 외 다른 옵션을 적용 시도하지 않는다.
            if (!tryApplyAudio(option.audioOption, ref changed))
            {
                return OptionApplyResult.Applied(EOptionCategory.Audio, changed);
            }

            if (controlOptionApplier.ApplyResolved(paths))
            {
                changed |= EOptionCategory.Control;
            }

            if (languageOptionApplier.ApplyResolved(locale))
            {
                changed |= EOptionCategory.Language;
            }

            // 프레임 끝에 처리되는 화면 전환은 마지막에 요청한다.
            if (videoOptionApplier.ApplyValidated(option.videoOption))
            {
                changed |= EOptionCategory.Video;
            }

            return OptionApplyResult.Applied(EOptionCategory.None, changed);
        }

        private bool tryApplyAudio(AudioOption option, ref EOptionCategory changed)
        {
            bool succeeded = audioOptionApplier.TryApplyValidated(option, out bool audioChanged);
            if (audioChanged)
            {
                changed |= EOptionCategory.Audio;
            }

            return succeeded;
        }
    }
}
