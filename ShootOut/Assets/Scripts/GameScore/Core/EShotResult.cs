namespace ShootOut.GameScore
{
    public enum EShotResult
    {
        Pending = 0, // 슛 입력 전
        Ongoing = 1, // 슛 입력 후 진행 중
        Goal = 2, // 득점 성공
        Saved = 3, // 골키퍼 선방
        Missed = 4, // 골대 빗나감
        TimeOut = 5, // 공 이동 시간 초과
        NoInput = 6 // 키커 입력 시간 초과
    }

    public static class ShotResultExtensions
    {
        public static bool IsCompleted(this EShotResult result)
        {
            return result != EShotResult.Pending && result != EShotResult.Ongoing;
        }

        // Allow Pending -> Goal/Saved/Missed to support instant simulations.
        public static bool CanRecord(this EShotResult current, EShotResult next)
        {
            if (current == EShotResult.Pending)
            {
                return next == EShotResult.Ongoing ||
                    next == EShotResult.Goal ||
                    next == EShotResult.Saved ||
                    next == EShotResult.Missed ||
                    next == EShotResult.NoInput;
            }

            if (current == EShotResult.Ongoing)
            {
                return next == EShotResult.Goal ||
                    next == EShotResult.Saved ||
                    next == EShotResult.Missed ||
                    next == EShotResult.TimeOut;
            }

            return false;
        }
    }
}
