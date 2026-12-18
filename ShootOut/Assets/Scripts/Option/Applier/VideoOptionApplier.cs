using UnityEngine;

namespace ShootOut.Option
{
    public sealed class VideoOptionApplier : IOptionApplier<VideoOption>
    {
        private readonly VideoOptionValidator validator;

        private int requestFrame = -1;
        private VideoOption requested;

        public VideoOptionApplier(VideoOptionValidator validator)
        {
            this.validator = validator
                ?? throw new System.ArgumentNullException(nameof(validator));
        }

        public bool TryApply(VideoOption option, out bool changed)
        {
            changed = false;

            if (!validator.IsValid(option))
            {
                return false;
            }

            changed = ApplyValidated(option);
            return true;
        }

        // 같은 프레임의 두 번째 요청은 아직 반영되지 않은 첫 요청을 기준으로 판단한다.
        internal bool ApplyValidated(VideoOption option)
        {
            bool pending = requestFrame == Time.frameCount && requested != null;
            int width = pending ? requested.width : Screen.width;
            int height = pending ? requested.height : Screen.height;
            FullScreenMode mode = pending ? requested.screenMode : Screen.fullScreenMode;

            if (width == option.width && height == option.height && mode == option.screenMode)
            {
                return false;
            }

            Screen.SetResolution(option.width, option.height, option.screenMode);
            requested = new VideoOption(option);
            requestFrame = Time.frameCount;
            return true;
        }
    }
}
