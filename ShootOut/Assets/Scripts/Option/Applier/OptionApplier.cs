using UnityEngine.Audio;
using UnityEngine.InputSystem;

namespace ShootOut.Option
{
    public sealed class OptionApplier
    {
        private readonly OptionValidator validator;

        private readonly LanguageOptionApplier languageOptionApplier;
        private readonly VideoOptionApplier videoOptionApplier;
        private readonly AudioOptionApplier audioOptionApplier;
        private readonly ControlOptionApplier controlOptionApplier;

        public OptionApplier(OptionValidator validator, AudioMixer audioMixer, InputActionAsset inputActions)
        {
            this.validator = validator ??
                throw new System.ArgumentNullException(nameof(validator));
            languageOptionApplier = new LanguageOptionApplier(validator.GetLanguageOptionValidator());
            videoOptionApplier = new VideoOptionApplier(validator.GetVideoOptionValidator());
            audioOptionApplier = new AudioOptionApplier(validator.GetAudioOptionValidator(), audioMixer);
            controlOptionApplier = new ControlOptionApplier(validator.GetControlOptionValidator(), inputActions);
        }
        
        public bool TryApply(Option option, out bool changed)
        {
            changed = false;
            if (option == null)
            {
                return false;
            }
            // 수정 필요
            if (!validator.IsValidOption(option))
            {
                return false;
            }

            bool languageApplied = languageOptionApplier.TryApply(option.languageOption, out bool languageChanged);
            bool videoApplied = videoOptionApplier.TryApply(option.videoOption, out bool videoChanged);
            bool audioApplied = audioOptionApplier.TryApply(option.audioOption, out bool audioChanged);
            bool controlApplied = controlOptionApplier.TryApply(option.controlOption, out bool controlChanged);

            if (languageApplied && videoApplied && audioApplied && controlApplied)
            {
                changed = languageChanged || videoChanged || audioChanged || controlChanged;
                return true;
            }

            return false;
        }
    }
}
