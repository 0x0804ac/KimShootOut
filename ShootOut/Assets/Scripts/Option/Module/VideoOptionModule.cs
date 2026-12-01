using System;
using System.Linq;
using UnityEngine;

namespace ShootOut.Option
{
    // 해상도 변경 후 확인 또는 이전 설정으로 복구 기능이 필요하다.
    public sealed class VideoOptionModule : IOptionModule
    {
        public bool Validate(OptionData data)
        {
            if (data.video == null)
            {
                Debug.LogWarning("Video option is null.");
                return false;
            }

            if (data.video.screenMode == FullScreenMode.ExclusiveFullScreen && !SupportsFullScreen())
            {
                Debug.LogWarning("Full screen mode is not supported on this platform.");
                return false;
            }

            if (data.video.resolution.width <= 0 || data.video.resolution.height <= 0)
            {
                Debug.LogWarning("Invalid resolution.");
                return false;
            }

            return true;
        }

        public void Apply(OptionData data)
        {
            VideoOption option = data.video;
            ResolutionOption resolution = option.resolution;

            // 연산 빈도를 줄이면 개선 가능
            Resolution closestResolution = getClosestResolution(resolution.width, resolution.height, resolution.GetRefreshRate());

            Screen.SetResolution(
                closestResolution.width,
                closestResolution.height,
                option.screenMode,
                closestResolution.refreshRateRatio);
        }

        public void ApplyDefault(OptionData data)
        {
            data.video = OptionDefaults.DefaultVideoOption();
            Apply(data);
        }

        public bool SupportsFullScreen()
        {
            return Application.platform == RuntimePlatform.WindowsPlayer ||
                Application.platform == RuntimePlatform.WindowsEditor;
        }

        private Resolution getClosestResolution(int width, int height, double refreshRate)
        {
            return Screen.resolutions
                .OrderBy(r => distance(r.width, r.height, width, height))
                .ThenBy(r => Math.Abs(r.refreshRateRatio.value - refreshRate))
                .First();
        }

        private double distance(int width1, int height1, int width2, int height2)
        {
            double x = (double)width1 - width2;
            double y = (double)height1 - height2;
            return x * x + y * y;
        }
    }
}
