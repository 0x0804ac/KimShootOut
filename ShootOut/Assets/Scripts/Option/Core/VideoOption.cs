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
            DisplayInfo screen = Screen.mainWindowDisplayInfo;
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

        internal bool ValueEquals(VideoOption other)
        {
            return other != null &&
                screenMode == other.screenMode &&
                width == other.width &&
                height == other.height;
        }
    }
}
