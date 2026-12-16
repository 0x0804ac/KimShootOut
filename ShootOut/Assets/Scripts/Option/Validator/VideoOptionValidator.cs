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

            if (!isValidScreenMode(option.screenMode))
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

            if (!isValidScreenMode(option.screenMode))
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

        private static bool isValidScreenMode(FullScreenMode mode)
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

            bool validWidth = option.width > 0;
            bool validHeight = option.height > 0;

            double targetWidth = option.width;
            double targetHeight = option.height;

            if (!validWidth || !validHeight)
            {
                DisplayInfo display = Screen.mainWindowDisplayInfo;

                if (display.width > 0 && display.height > 0)
                {
                    // 유효한 width 또는 height가 있다면 나머지 하나를 화면 비율을 바탕으로 결정
                    if (validWidth)
                    {
                        targetHeight = targetWidth * display.height / display.width;
                    }
                    else if (validHeight)
                    {
                        targetWidth = targetHeight * display.width / display.height;
                    }
                    else
                    {
                        // width와 height 모두 유효하지 않다면 화면 해상도를 바탕으로 계산
                        targetWidth = display.width;
                        targetHeight = display.height;
                    }
                }
                else
                {
                    targetWidth = resolutions[0].width;
                    targetHeight = resolutions[0].height;
                }
            }

            bool preserveWidth = validWidth && !validHeight; // width만 유효하기 때문에 width를 보존
            bool preserveHeight = !validWidth && validHeight; // height만 유효하기 때문에 height를 보존

            bool foundPreferred = false;
            double minDistanceSquared = double.PositiveInfinity;
            Resolution bestResolution = resolutions[0];

            foreach (Resolution resolution in resolutions)
            {
                if (matchesResolution(option.width, option.height, resolution))
                {
                    // 일치하는 해상도 발견 시 추가 작업 불필요
                    return;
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

            option.width = bestResolution.width;
            option.height = bestResolution.height;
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
