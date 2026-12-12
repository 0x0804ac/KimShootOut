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

            if (!validateScreenMode(option.screenMode))
            {
                return false;
            }

            if (option.screenMode == FullScreenMode.ExclusiveFullScreen)
            {
                return validateFullScreenResolution(option, Screen.resolutions);
            }
            else
            {
                return validateResolution(option);
            }
        }

        public VideoOption Repair(VideoOption option)
        {
            if (option == null)
            {
                return OptionDefaults.DefaultVideoOption();
            }

            if (!validateScreenMode(option.screenMode))
            {
                repairScreenMode(option);
            }

            if (option.screenMode == FullScreenMode.ExclusiveFullScreen)
            {
                repairFullScreenResolution(option, Screen.resolutions);
            }
            else
            {
                repairResolution(option);
            }

            return option;
        }

        private static bool validateScreenMode(FullScreenMode mode)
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

        private static bool validateFullScreenResolution(
            VideoOption option,
            Resolution[] resolutions)
        {
            foreach (Resolution resolution in resolutions)
            {
                if (option.width == resolution.width &&
                    option.height == resolution.height)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool validateResolution(VideoOption option)
        {
            DisplayInfo display = Screen.mainWindowDisplayInfo;
            int width = option.width;
            int height = option.height;
            return width > 0 && width <= display.width &&
                height > 0 && height <= display.height;
        }

        private static void repairScreenMode(VideoOption option)
        {
            option.screenMode = FullScreenMode.FullScreenWindow;
        }

        private static void repairFullScreenResolution(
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
                if (option.width == resolution.width &&
                    option.height == resolution.height)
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
            int displayWidth = display.width;
            int displayHeight = display.height;
            int width = option.width;
            int height = option.height;

            if (width <= 0 || width > displayWidth)
            {
                option.width = displayWidth;
            }
            if (height <= 0 || height > displayHeight)
            {
                option.height = displayHeight;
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
    }
}
