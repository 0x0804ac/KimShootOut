using UnityEngine;

namespace ShootOut.Option
{
    public sealed class VideoOptionApplier : IOptionApplier<VideoOption>
    {
        private readonly VideoOptionValidator validator;

        public VideoOptionApplier(VideoOptionValidator validator)
        {
            this.validator = validator ??
                throw new System.ArgumentNullException(nameof(validator));
        }

        public bool TryApply(VideoOption option, out bool changed)
        {
            changed = false;

            if (!validator.IsValid(option))
            {
                return false;
            }

            if (Screen.width == option.width &&
                Screen.height == option.height &&
                Screen.fullScreenMode == option.screenMode)
            {
                return true;
            }

            Screen.SetResolution(option.width, option.height, option.screenMode);
            changed = true;
            return true;
        }
    }
}
