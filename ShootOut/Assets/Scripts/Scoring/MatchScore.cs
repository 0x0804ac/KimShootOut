using System;
using System.Collections.Generic;

namespace ShootOut.Scoring
{
    // 한 매치 시도의 라운드 기록과 누적 점수를 함께 갱신한다.
    public sealed class MatchScore
    {
        private readonly int totalRounds;
        private readonly List<RoundScore> roundList;
        private readonly ETeam firstTeam;
        private EMatchResult result;
        private int homeCompletedShots;
        private int awayCompletedShots;
        private int homeScore;
        private int awayScore;

        internal MatchScore(int totalRounds, ETeam firstTeam)
        {
            this.totalRounds = totalRounds;
            this.firstTeam = firstTeam;
            roundList = new List<RoundScore>(totalRounds);
            for (int index = 0; index < totalRounds; index++)
            {
                roundList.Add(default);
            }
        }

        public int GetTotalRounds()
        {
            return totalRounds;
        }

        public EMatchResult GetResult()
        {
            return result;
        }

        public RoundScore GetRoundScore(int roundIndex)
        {
            return roundList[roundIndex];
        }

        public int GetScore(ETeam team)
        {
            return select(team, homeScore, awayScore);
        }

        public int GetCompletedShots(ETeam team)
        {
            return select(team, homeCompletedShots, awayCompletedShots);
        }

        // 무효가 된 시도는 동전 던지기부터 재시작할 때까지 조회할 수 있다.
        public bool NeedsReplay()
        {
            return result == EMatchResult.Ongoing &&
                homeCompletedShots == totalRounds &&
                awayCompletedShots == totalRounds &&
                homeScore == awayScore;
        }

        internal bool TryRecord(int roundIndex, ETeam team, EShotResult shot)
        {
            ETeam next = homeCompletedShots == awayCompletedShots ? firstTeam :
                (homeCompletedShots < awayCompletedShots ? ETeam.Home : ETeam.Away);
            if (result != EMatchResult.Ongoing || next != team || roundIndex != GetCompletedShots(team) ||
                roundIndex >= totalRounds)
            {
                return false;
            }

            RoundScore round = roundList[roundIndex];
            EShotResult previous = round.GetShot(team);
            bool allowed = previous switch
            {
                EShotResult.Pending => shot == EShotResult.Ongoing || shot == EShotResult.NoInput,
                EShotResult.Ongoing => shot == EShotResult.Goal || shot == EShotResult.Saved ||
                    shot == EShotResult.Missed || shot == EShotResult.TimeOut,
                _ => false
            };
            if (!allowed)
            {
                return false;
            }

            roundList[roundIndex] = team == ETeam.Home ? new RoundScore(shot, round.away) : new RoundScore(round.home, shot);
            if (shot == EShotResult.Ongoing)
            {
                return true;
            }

            int points = shot == EShotResult.Goal ? 1 : 0;
            if (team == ETeam.Home)
            {
                homeCompletedShots++;
                homeScore += points;
            }
            else
            {
                awayCompletedShots++;
                awayScore += points;
            }

            // 지고 있는 팀이 동점을 만들 수 없다면 즉시 끝난다.
            if (homeScore - awayScore > totalRounds - awayCompletedShots)
            {
                result = EMatchResult.HomeWin;
            }
            else if (awayScore - homeScore > totalRounds - homeCompletedShots)
            {
                result = EMatchResult.AwayWin;
            }

            return true;
        }

        internal void Forfeit(ETeam team)
        {
            result = team == ETeam.Home ? EMatchResult.HomeForfeit : EMatchResult.AwayForfeit;
        }

        private static int select(ETeam team, int home, int away)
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
