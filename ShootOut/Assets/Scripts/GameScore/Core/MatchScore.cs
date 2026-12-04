using System;
using System.Collections.Generic;

namespace ShootOut.GameScore
{
    [Serializable]
    public sealed class MatchScore
    {
        private readonly int totalRounds;
        private readonly ETeam firstTeam;
        private readonly List<RoundScore> roundList;
        private readonly IReadOnlyList<RoundScore> readOnlyRoundList;

        private EMatchResult result;
        private int homeScore;
        private int awayScore;
        private int homeCompletedShots;
        private int awayCompletedShots;

        internal MatchScore(int totalRounds, ETeam firstTeam)
        {
            if (totalRounds <= 0)
            {
                throw new ArgumentOutOfRangeException("Invalid number of rounds:", nameof(totalRounds));
            }

            this.totalRounds = totalRounds;
            this.firstTeam = firstTeam;
            roundList = new List<RoundScore>(totalRounds);
            readOnlyRoundList = roundList.AsReadOnly();

            result = EMatchResult.Ongoing;
            homeScore = 0;
            awayScore = 0;
            homeCompletedShots = 0;
            awayCompletedShots = 0;
        }

        public int GetTotalRounds()
        {
            return totalRounds;
        }

        public ETeam GetFirstTeam()
        {
            return firstTeam;
        }

        public IReadOnlyList<RoundScore> GetRoundList()
        {
            return readOnlyRoundList;
        }

        public EMatchResult GetMatchResult()
        {
            return result;
        }

        public int GetHomeScore()
        {
            return homeScore;
        }

        public int GetAwayScore()
        {
            return awayScore;
        }

        public int GetScore(ETeam team)
        {
            switch (team)
            {
                case ETeam.Home:
                    return homeScore;
                case ETeam.Away:
                    return awayScore;
                default:
                    throw new ArgumentOutOfRangeException(nameof(team));
            }
        }

        public int GetHomeCompletedShots()
        {
            return homeCompletedShots;
        }

        public int GetAwayCompletedShots()
        {
            return awayCompletedShots;
        }

        public int GetCompletedShots(ETeam team)
        {
            switch (team)
            {
                case ETeam.Home:
                    return homeCompletedShots;
                case ETeam.Away:
                    return awayCompletedShots;
                default:
                    return -1;
            }
        }

        public int GetCurrentRoundNumber()
        {
            return readOnlyRoundList.Count;
        }

        public RoundScore GetCurrentRound()
        {
            return roundList.Count == 0 ? null : roundList[^1];
        }

        public bool IsCompletedMatch()
        {
            return result.IsCompleted();
        }

        // 다음 차례에 어느 팀에서 슛을 할 수 있는지 판단
        public ETeam NextTeam()
        {
            if (homeCompletedShots == awayCompletedShots)
            {
                return firstTeam;
            }
            else if (homeCompletedShots == awayCompletedShots - 1)
            {
                return ETeam.Home;
            }
            else if (homeCompletedShots - 1 == awayCompletedShots)
            {
                return ETeam.Away;
            }
            else
            {
                throw new Exception($"Invalid match state after {homeCompletedShots} home shots and {awayCompletedShots} away shots");
            }
        }

        // Pending/Ongoing으로의 상태 변화는 점수나 슛 횟수를 늘리지 않는다.
        internal bool TryRecordScore(ETeam team, EShotResult shotResult, out EMatchResult matchResult)
        {
            matchResult = result;

            if (!team.IsValid())
            {
                return false;
            }

            if (GetCurrentRoundNumber() == 0 || IsCompletedMatch())
            {
                return false;
            }

            if (NextTeam() != team)
            {
                return false;
            }

            RoundScore currentRound = GetCurrentRound();
            if (!currentRound.TryRecord(team, shotResult, out bool shotFinished, out bool scored))
            {
                return false;
            }

            if (shotFinished)
            {
                recordShot(team, scored);
                evaluateResult();
                matchResult = result;
            }

            return true;
        }

        internal bool TryStartNextRound()
        {
            if (IsCompletedMatch())
            {
                return false;
            }

            if (GetCurrentRoundNumber() > 0 && !GetCurrentRound().IsCompletedRound())
            {
                return false;
            }

            addRound();
            return true;
        }

        internal bool TryForfeitMatch(ETeam forfeitingTeam)
        {
            if (IsCompletedMatch() || !forfeitingTeam.IsValid())
            {
                return false;
            }

            recordForfeitMatch(forfeitingTeam);
            return true;
        }

        private void addRound()
        {
            roundList.Add(new RoundScore(roundList.Count + 1));
        }

        private void recordForfeitMatch(ETeam team)
        {
            switch (team)
            {
                case ETeam.Home:
                    result = EMatchResult.HomeForfeit;
                    return;
                case ETeam.Away:
                    result = EMatchResult.AwayForfeit;
                    return;
                default:
                    return;
            }
        }

        private void recordShot(ETeam team, bool scored)
        {
            if (!team.IsValid())
            {
                return;
            }

            incrementCompletedShot(team);
            if (scored)
            {
                incrementScore(team);
            }
        }

        private void incrementCompletedShot(ETeam team)
        {
            switch (team)
            {
                case ETeam.Home:
                    homeCompletedShots++;
                    return;
                case ETeam.Away:
                    awayCompletedShots++;
                    return;
                default:
                    return;
            }
        }

        private void incrementScore(ETeam team)
        {
            switch (team)
            {
                case ETeam.Home:
                    homeScore++;
                    return;
                case ETeam.Away:
                    awayScore++;
                    return;
                default:
                    return;
            }
        }

        private void evaluateResult()
        {
            if (readOnlyRoundList.Count == totalRounds && readOnlyRoundList[^1].IsCompletedRound())
            {
                recordResult(true);
            }
            else
            {
                int remainingHomeShots = totalRounds - homeCompletedShots;
                int remainingAwayShots = totalRounds - awayCompletedShots;

                if (homeScore > awayScore + remainingAwayShots ||
                    awayScore > homeScore + remainingHomeShots)
                {
                    recordResult(false);
                }
            }
        }

        private void recordResult(bool completed)
        {
            if (homeScore > awayScore)
            {
                result = EMatchResult.HomeWin;
            }
            else if (homeScore < awayScore)
            {
                result = EMatchResult.AwayWin;
            }
            else if (completed)
            {
                result = EMatchResult.Draw;
            }
        }
    }
}
