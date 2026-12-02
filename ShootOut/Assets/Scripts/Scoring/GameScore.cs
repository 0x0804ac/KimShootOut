using System;
using System.Collections.Generic;

namespace ShootOut.Scoring
{
    // 경기 전체의 점수 변경 진입점. 매치와 경기의 결과가 모두 확정된 뒤 한 번만 변경을 알린다.
    public sealed class GameScore
    {
        private readonly int totalMatches;
        private readonly int totalRounds;
        private readonly List<MatchScore> matchList = new List<MatchScore>();
        private EGameResult result;
        private int homeWins;
        private int awayWins;

        public event Action ScoreChanged;

        public GameScore(int totalMatches, int totalRounds)
        {
            if (totalMatches < 1 || totalMatches % 2 == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(totalMatches));
            }

            if (totalRounds < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(totalRounds));
            }

            this.totalMatches = totalMatches;
            this.totalRounds = totalRounds;
        }

        public int GetTotalMatches()
        {
            return totalMatches;
        }

        public int GetMatchCount()
        {
            return matchList.Count;
        }

        public MatchScore GetMatchScore(int matchIndex)
        {
            return matchList[matchIndex];
        }

        public EGameResult GetResult()
        {
            return result;
        }

        public int GetWins(ETeam team)
        {
            switch (team)
            {
                case ETeam.Home:
                    return homeWins;
                case ETeam.Away:
                    return awayWins;
                default:
                    throw new ArgumentOutOfRangeException(nameof(team));
            }
        }

        // 동전 던지기의 선공 팀을 받는다. 재매치는 같은 매치 번호에서 새 시도로 교체한다.
        public bool TryStartMatch(ETeam firstTeam, out MatchScore match)
        {
            match = null;
            if (result != EGameResult.Ongoing || !isTeam(firstTeam) || activeMatch() != null)
            {
                return false;
            }

            match = new MatchScore(totalRounds, firstTeam);
            if (matchList.Count > 0 && matchList[^1].NeedsReplay())
            {
                matchList[^1] = match;
            }
            else
            {
                matchList.Add(match);
            }

            ScoreChanged?.Invoke();
            return true;
        }

        public bool TryBeginShot(MatchScore match, int roundIndex, ETeam team)
        {
            if (match == null || match != activeMatch() || !match.TryRecord(roundIndex, team, EShotResult.Ongoing))
            {
                return false;
            }

            ScoreChanged?.Invoke();
            return true;
        }

        // 시도 인스턴스와 라운드를 함께 확인해 재매치 전의 지연된 결과나 중복 기록을 거부한다.
        public EShotRecordResult TryCompleteShot(MatchScore match, int roundIndex, ETeam team, EShotResult shot)
        {
            if (match == null || match != activeMatch() || shot == EShotResult.Ongoing ||
                !match.TryRecord(roundIndex, team, shot))
            {
                return EShotRecordResult.Rejected;
            }

            EShotRecordResult outcome = EShotRecordResult.Recorded;
            if (match.NeedsReplay())
            {
                outcome = EShotRecordResult.ReplayRequired;
            }
            else if (match.GetResult() != EMatchResult.Ongoing)
            {
                countWin(match.GetResult());
                outcome = result == EGameResult.Ongoing ? EShotRecordResult.MatchEnded : EShotRecordResult.GameEnded;
            }

            ScoreChanged?.Invoke();
            return outcome;
        }

        public bool TryForfeitMatch(MatchScore match, ETeam team)
        {
            if (match == null || match != activeMatch() || !isTeam(team))
            {
                return false;
            }

            match.Forfeit(team);
            countWin(match.GetResult());
            ScoreChanged?.Invoke();
            return true;
        }

        public bool TryForfeitGame(ETeam team)
        {
            if (result != EGameResult.Ongoing || !isTeam(team))
            {
                return false;
            }

            MatchScore match = activeMatch();
            if (match != null)
            {
                match.Forfeit(team);
                countWin(match.GetResult());
            }

            // 현재 매치로 목표 승수에 도달하나, 그래도 경기 결과는 기권으로 기록한다.
            result = team == ETeam.Home ? EGameResult.HomeForfeit : EGameResult.AwayForfeit;
            ScoreChanged?.Invoke();
            return true;
        }

        private MatchScore activeMatch()
        {
            if (result != EGameResult.Ongoing || matchList.Count == 0)
            {
                return null;
            }

            MatchScore last = matchList[^1];
            return last.GetResult() == EMatchResult.Ongoing && !last.NeedsReplay() ? last : null;
        }

        private void countWin(EMatchResult winner)
        {
            if (winner == EMatchResult.HomeWin || winner == EMatchResult.AwayForfeit)
            {
                homeWins++;
            }
            else
            {
                awayWins++;
            }

            int needed = totalMatches / 2 + 1;
            if (homeWins == needed)
            {
                result = EGameResult.HomeWin;
            }
            else if (awayWins == needed)
            {
                result = EGameResult.AwayWin;
            }
        }

        private static bool isTeam(ETeam team)
        {
            return team == ETeam.Home || team == ETeam.Away;
        }
    }
}
