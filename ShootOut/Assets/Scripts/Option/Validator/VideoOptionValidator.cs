using UnityEngine;

namespace ShootOut.Option
{
    public sealed class VideoOptionValidator : IOptionValidator<VideoOption>
    {
        public bool IsValid(VideoOption option)
        {
            if (option == null)
            {
                return false;
            }

            if (!IsValidScreenMode(option.screenMode))
            {
                return false;
            }

            if (option.screenMode == FullScreenMode.ExclusiveFullScreen)
            {
                return isValidExclusiveResolution(
                    option.width,
                    option.height,
                    Screen.resolutions);
            }
            else
            {
                return isValidResolution(option);
            }
        }

        public VideoOption Repair(VideoOption option)
        {
            if (option == null)
            {
                return OptionDefaults.DefaultVideoOption();
            }

            if (!IsValidScreenMode(option.screenMode))
            {
                repairScreenMode(option);
            }

            if (option.screenMode == FullScreenMode.ExclusiveFullScreen)
            {
                repairExclusiveResolution(option, Screen.resolutions);
            }
            else
            {
                repairResolution(option);
            }

            return option;
        }

        internal static bool IsValidScreenMode(FullScreenMode mode)
        {
            switch (mode)
            {
                case FullScreenMode.Windowed:
                case FullScreenMode.FullScreenWindow:
                    return true;

                case FullScreenMode.MaximizedWindow:
                    return Application.platform is
                        RuntimePlatform.WindowsPlayer
                        or RuntimePlatform.WindowsEditor
                        or RuntimePlatform.OSXPlayer
                        or RuntimePlatform.OSXEditor;

                case FullScreenMode.ExclusiveFullScreen:
                    return Application.platform is
                        RuntimePlatform.WindowsPlayer
                        or RuntimePlatform.WindowsEditor;

                default:
                    return false;
            }
        }

        private static bool isValidExclusiveResolution(
            int width,
            int height,
            Resolution[] resolutions)
        {
            foreach (Resolution resolution in resolutions)
            {
                if (matchesResolution(width, height, resolution))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool isValidResolution(VideoOption option)
        {
            DisplayInfo display = Screen.mainWindowDisplayInfo;
            int width = option.width;
            int height = option.height;
            return isValidDimension(width, display.width) &&
                isValidDimension(height, display.height);
        }

        private static void repairScreenMode(VideoOption option)
        {
            option.screenMode = FullScreenMode.FullScreenWindow;
        }

        private static void repairExclusiveResolution(
            VideoOption option,
            Resolution[] resolutions)
        {
            if (resolutions.Length == 0)
            {
                repairScreenMode(option);
                repairResolution(option);
                return;
            }

            (double width, double height) = getTargetSize(option, resolutions[0]);
            Resolution best = findClosestResolution(option, resolutions, width, height);
            option.width = best.width;
            option.height = best.height;
        }

        // 한쪽 치수만 있으면 현재 모니터의 화면 크기 비율로 다른 쪽을 추정한다.
        private static (double width, double height) getTargetSize(VideoOption option, Resolution fallback)
        {
            double width = option.width;
            double height = option.height;
            if (width > 0 && height > 0)
            {
                return (width, height);
            }

            DisplayInfo display = Screen.mainWindowDisplayInfo;
            if (display.width <= 0 || display.height <= 0)
            {
                return (fallback.width, fallback.height);
            }

            if (width > 0)
            {
                return (width, width * display.height / display.width);
            }

            if (height > 0)
            {
                return (height * display.width / display.height, height);
            }

            return (display.width, display.height);
        }

        // 한쪽만 유효한 치수를 보존할 수 있으면 그 후보들 중에서 거리가 가장 가까운 것을 고른다.
        private static Resolution findClosestResolution(
            VideoOption option,
            Resolution[] resolutions,
            double targetWidth,
            double targetHeight)
        {
            bool preserveWidth = option.width > 0 && option.height <= 0;
            bool preserveHeight = option.width <= 0 && option.height > 0;

            bool foundPreferred = false;
            double minDistanceSquared = double.PositiveInfinity;
            Resolution bestResolution = resolutions[0];

            foreach (Resolution resolution in resolutions)
            {
                if (matchesResolution(option.width, option.height, resolution))
                {
                    return resolution;
                }

                // width 또는 height 중 하나가 유효할 때, 그 하나가 일치할 경우
                bool preferred =
                    (preserveWidth && option.width == resolution.width) ||
                    (preserveHeight && option.height == resolution.height);

                if (foundPreferred && !preferred)
                {
                    continue;
                }

                double distanceSquared = getDistanceSquared(
                    targetWidth, targetHeight,
                    resolution.width, resolution.height);

                if ((preferred && !foundPreferred) ||
                    distanceSquared < minDistanceSquared)
                {
                    foundPreferred = preferred;
                    minDistanceSquared = distanceSquared;
                    bestResolution = resolution;
                }
            }

            return bestResolution;
        }

        private static void repairResolution(VideoOption option)
        {
            DisplayInfo display = Screen.mainWindowDisplayInfo;

            if (!isValidDimension(option.width, display.width))
            {
                option.width = display.width;
            }

            if (!isValidDimension(option.height, display.height))
            {
                option.height = display.height;
            }
        }

        private static double getDistanceSquared(
            double width1, double height1,
            double width2, double height2)
        {
            double widthDifference = width1 - width2;
            double heightDifference = height1 - height2;

            return widthDifference * widthDifference + heightDifference * heightDifference;
        }

        private static bool isValidDimension(int value, int maximum)
        {
            return value > 0 && value <= maximum;
        }

        private static bool matchesResolution(
            int width,
            int height,
            Resolution resolution)
        {
            return width == resolution.width &&
                height == resolution.height;
        }
    }
}
