namespace ShootOut.GameScore
{
    public enum EMatchResult
    {
        Ongoing = 0, // 매치 진행 중
        HomeWin = 1, // 홈 팀 승리
        AwayWin = 2, // 원정 팀 승리
        HomeForfeit = 3, // 홈 팀 기권
        AwayForfeit = 4, // 원정 팀 기권
        Draw = 5 // 무승부(재경기)
    }

    public static class MatchResultExtensions
    {
        public static bool IsCompleted(this EMatchResult result)
        {
            return result != EMatchResult.Ongoing;
        }

        public static bool IsWinFor(this EMatchResult result, ETeam team)
        {
            if (team == ETeam.Home)
            {
                return result == EMatchResult.HomeWin || result == EMatchResult.AwayForfeit;
            }

            if (team == ETeam.Away)
            {
                return result == EMatchResult.AwayWin || result == EMatchResult.HomeForfeit;
            }

            return false;
        }

        public static bool IsLoseFor(this EMatchResult result, ETeam team)
        {
            if (team == ETeam.Home)
            {
                return result == EMatchResult.AwayWin || result == EMatchResult.HomeForfeit;
            }

            if (team == ETeam.Away)
            {
                return result == EMatchResult.HomeWin || result == EMatchResult.AwayForfeit;
            }

            return false;
        }
    }
}
