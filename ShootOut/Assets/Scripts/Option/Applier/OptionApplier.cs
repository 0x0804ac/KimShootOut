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

        /*
        향후 Audio Mixer 구성이 확정되어 Audio Mixer 에셋이 필수가 되면
        생성자에서 검사하고
        Apply와 ApplyAvailable을 Apply로 통합한다.
        */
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
            if (includeAudio && !tryApplyAudio(option.audioOption, ref changed))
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
            if (audioOptionApplier == null)
            {
                return false;
            }

            bool succeeded = audioOptionApplier.TryApplyValidated(option, out bool audioChanged);
            if (audioChanged)
            {
                changed |= EOptionCategory.Audio;
            }

            return succeeded;
        }
    }
}
