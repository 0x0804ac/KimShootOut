using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace ShootOut.Preferences
{
    // 모니터가 바뀔 때마다 옵션을 다시 구한다. 창 모드에서는 주사율을 구분하지 않는다.
    public sealed class DisplayOptions
    {
        private const int DISPLAY_CHANGE_TIME_LIMIT = 3;

        private readonly List<FullscreenResolution> fullscreenList;
        private readonly List<ScreenResolution> windowedList;
        private readonly FullscreenResolution desktopResolution;

        public DisplayOptions(Resolution[] supported, DisplayInfo display)
        {
            desktopResolution = fromMode(display.width, display.height, display.refreshRate);
            fullscreenList = supported
                .Select(r => fromMode(r.width, r.height, r.refreshRateRatio))
                .Where(r => r.size.width > 0 && r.size.height > 0)
                .GroupBy(r => (r.size, r.GetHertz()))
                .Select(group => group.First())
                .OrderBy(r => r.size.width).ThenBy(r => r.size.height).ThenBy(r => r.GetHertz())
                .ToList();
            if (fullscreenList.Count == 0)
            {
                fullscreenList.Add(desktopResolution);
            }

            windowedList = fullscreenList.Select(r => r.size).Distinct().ToList();
        }

        public static DisplayOptions ReadMonitor()
        {
            return new DisplayOptions(Screen.resolutions, Screen.mainWindowDisplayInfo);
        }

        public IReadOnlyList<FullscreenResolution> GetFullscreenOptions()
        {
            return fullscreenList;
        }

        public IReadOnlyList<ScreenResolution> GetWindowedOptions()
        {
            return windowedList;
        }

        public static bool SupportsExclusive()
        {
            return Application.platform == RuntimePlatform.WindowsPlayer ||
                Application.platform == RuntimePlatform.WindowsEditor;
        }

        public VideoPreferencesData CreateDefaults()
        {
            VideoPreferencesData defaults = new VideoPreferencesData
            {
                displayMode = SupportsExclusive() ? EDisplayMode.ExclusiveFullscreen : EDisplayMode.Borderless,
                windowedResolution = desktopResolution.size,
                fullscreenResolution = desktopResolution
            };
            defaults.windowedResolution = closestWindowedResolution(defaults.windowedResolution);
            defaults.fullscreenResolution = closestFullscreenResolution(defaults.fullscreenResolution);
            return defaults;
        }

        // video의 화면 모드에 따라서 현재 모니터가 지원하는 값을 반영
        public void ResolveActive(VideoPreferencesData video)
        {
            if (!Enum.IsDefined(typeof(EDisplayMode), video.displayMode) ||
                (video.displayMode == EDisplayMode.ExclusiveFullscreen && !SupportsExclusive()))
            {
                video.displayMode = EDisplayMode.Borderless;
            }

            if (video.displayMode == EDisplayMode.Windowed)
            {
                video.windowedResolution = closestWindowedResolution(video.windowedResolution);
            }
            else if (video.displayMode == EDisplayMode.ExclusiveFullscreen)
            {
                video.fullscreenResolution = closestFullscreenResolution(video.fullscreenResolution);
            }
        }

        public static (FullScreenMode mode, ScreenResolution size, RefreshRate rate) Capture()
        {
            return (Screen.fullScreenMode,
                new ScreenResolution(Screen.width, Screen.height),
                Screen.currentResolution.refreshRateRatio);
        }

        public Task<bool> TryApplyAsync(VideoPreferencesData video)
        {
            switch (video.displayMode)
            {
                case EDisplayMode.Windowed:
                    return TrySetAsync(FullScreenMode.Windowed, video.windowedResolution, default);
                case EDisplayMode.ExclusiveFullscreen:
                    FullscreenResolution target = video.fullscreenResolution;
                    RefreshRate rate = new RefreshRate
                    {
                        numerator = target.numerator, denominator = target.denominator
                    };
                    return TrySetAsync(FullScreenMode.ExclusiveFullScreen, target.size, rate);
                default:
                    return TrySetAsync(FullScreenMode.FullScreenWindow, desktopResolution.size, default);
            }
        }

        // Unity는 요청한 프레임의 끝에서 화면을 바꾼다. 실제 플레이어의 전환을 확인한 뒤 저장한다.
        public static async Task<bool> TrySetAsync(FullScreenMode mode, ScreenResolution size, RefreshRate rate)
        {
            if (Application.isEditor)
            {
                return true; // Game 뷰는 데스크톱 플레이어의 독점 모드나 창 크기를 재현하지 않는다.
            }

            Screen.SetResolution(size.width, size.height, mode, rate);
            double deadline = Time.realtimeSinceStartupAsDouble + DISPLAY_CHANGE_TIME_LIMIT;
            do
            {
                await Awaitable.NextFrameAsync(Application.exitCancellationToken);
                bool correctRate =
                    mode != FullScreenMode.ExclusiveFullScreen ||
                    rate.denominator == 0 ||
                    Math.Abs(Screen.currentResolution.refreshRateRatio.value - rate.value) < 0.001;
                if (Screen.fullScreenMode == mode &&
                    Screen.width == size.width &&
                    Screen.height == size.height &&
                    correctRate)
                {
                    return true;
                }
            }
            while (Time.realtimeSinceStartupAsDouble < deadline);

            return false;
        }

        private FullscreenResolution closestFullscreenResolution(FullscreenResolution target)
        {
            ///*
            if (target.size.width <= 0 || target.size.height <= 0)
            {
                target = desktopResolution;
            }
            //*/
            double hertz = target.denominator == 0 ? desktopResolution.GetHertz() : target.GetHertz();
            return fullscreenList.OrderBy(r => distance(r.size, target.size))
                .ThenBy(r => Math.Abs(r.GetHertz() - hertz)).First();
        }

        private ScreenResolution closestWindowedResolution(ScreenResolution target)
        {
            ///*
            if (target.width <= 0 || target.height <= 0)
            {
                target = desktopResolution.size;
            }
            //*/
            return windowedList.OrderBy(size => distance(size, target)).First();
        }

        private static double distance(ScreenResolution a, ScreenResolution b)
        {
            double x = (double)a.width - b.width;
            double y = (double)a.height - b.height;
            return x * x + y * y;
        }

        private static FullscreenResolution fromMode(int width, int height, RefreshRate rate)
        {
            return new FullscreenResolution
            {
                size = new ScreenResolution(Mathf.Max(1, width), Mathf.Max(1, height)),
                numerator = rate.numerator,
                denominator = rate.denominator
            };
        }
    }
}
