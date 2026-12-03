namespace ShootOut.GameScore
{
    public enum EGameResult
    {
        Ongoing = 0, // 경기 진행 중
        HomeWin = 1, // 홈 팀 승리
        AwayWin = 2, // 원정 팀 승리
        HomeForfeit = 3, // 홈 팀 기권
        AwayForfeit = 4 // 원정 팀 기권
    }

    public static class GameResultExtensions
    {
        public static bool IsCompleted(this EGameResult result)
        {
            return result != EGameResult.Ongoing;
        }

        public static bool IsWinFor(this EGameResult result, ETeam team)
        {
            if (team == ETeam.Home)
            {
                return result == EGameResult.HomeWin || result == EGameResult.AwayForfeit;
            }

            if (team == ETeam.Away)
            {
                return result == EGameResult.AwayWin || result == EGameResult.HomeForfeit;
            }

            return false;
        }

        public static bool IsLoseFor(this EGameResult result, ETeam team)
        {
            if (team == ETeam.Home)
            {
                return result == EGameResult.AwayWin || result == EGameResult.HomeForfeit;
            }

            if (team == ETeam.Away)
            {
                return result == EGameResult.HomeWin || result == EGameResult.AwayForfeit;
            }

            return false;
        }
    }
}
