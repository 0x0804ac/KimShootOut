using System;
using UnityEngine;

namespace ShootOut.Option
{
    [Serializable]
    public sealed class VideoOption : IOption
    {
        public FullScreenMode screenMode;
        public int width;
        public int height;

        public VideoOption()
        {
            var screen = GetDisplaySize();
            screenMode = FullScreenMode.FullScreenWindow;
            width = screen.width;
            height = screen.height;
        }

        public VideoOption(VideoOption original)
        {
            screenMode = original.screenMode;
            width = original.width;
            height = original.height;
        }

        public VideoOption(FullScreenMode screenMode, int width, int height)
        {
            this.screenMode = screenMode;
            this.width = width;
            this.height = height;
        }

        internal static (int width, int height) GetDisplaySize()
        {
            DisplayInfo display = Screen.mainWindowDisplayInfo;
            if (display.width > 0 && display.height > 0)
            {
                return (display.width, display.height);
            }

            // 배치 모드 등에서 창이 없으면 기본값과 검증에 현재 디스플레이 해상도를 사용한다.
            Resolution resolution = Screen.currentResolution;
            return (resolution.width, resolution.height);
        }

        internal bool ValueEquals(VideoOption other)
        {
            return other != null &&
                screenMode == other.screenMode &&
                width == other.width &&
                height == other.height;
        }
    }
}
