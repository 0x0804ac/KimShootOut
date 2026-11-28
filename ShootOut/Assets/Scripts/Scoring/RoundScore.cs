using System;

namespace ShootOut.Scoring
{
    // 값 복사본을 점수판에 제공해 한 슛의 결과를 외부에서 덮어쓸 수 없게 한다.
    public readonly struct RoundScore
    {
        public readonly EShotResult home;
        public readonly EShotResult away;

        internal RoundScore(EShotResult home, EShotResult away)
        {
            this.home = home;
            this.away = away;
        }

        public EShotResult GetShot(ETeam team)
        {
            return team switch
            {
                ETeam.Home => home,
                ETeam.Away => away,
                _ => throw new ArgumentOutOfRangeException(nameof(team))
            };
        }
    }
}
