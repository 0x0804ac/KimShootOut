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
            this.audioOptionApplier = audioOptionApplier;
                // ?? throw new ArgumentNullException(nameof(audioOptionApplier));
            this.controlOptionApplier = controlOptionApplier
                ?? throw new ArgumentNullException(nameof(controlOptionApplier));
        }

        public bool CanApplyAudio()
        {
            return audioOptionApplier != null;
        }

        public OptionApplyResult Apply(Option option)
        {
            return apply(option, includeAudio: true);
        }

        internal OptionApplyResult ApplyAvailable(Option option)
        {
            return apply(option, CanApplyAudio());
        }

        private OptionApplyResult apply(Option option, bool includeAudio)
        {
            if (!validator.TryResolve(option, out Locale locale, out Dictionary<Guid, string> paths))
            {
                return OptionApplyResult.Invalid();
            }

            EOptionCategory changed = EOptionCategory.None;

            // 믹서 오류가 나면 오디오 외 다른 옵션을 적용 시도하지 않는다.
            if (includeAudio)
            {
                if (audioOptionApplier == null)
                {
                    return OptionApplyResult.Applied(EOptionCategory.Audio, changed);
                }

                bool succeeded = audioOptionApplier.TryApplyValidated(option.audioOption, out bool audioChanged);
                if (audioChanged)
                {
                    changed |= EOptionCategory.Audio;
                }

                if (!succeeded)
                {
                    return OptionApplyResult.Applied(EOptionCategory.Audio, changed);
                }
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
    }
}
