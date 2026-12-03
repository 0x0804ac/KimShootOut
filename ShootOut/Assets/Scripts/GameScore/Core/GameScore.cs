using System;
using System.Collections.Generic;

namespace ShootOut.GameScore
{
    [Serializable]
    public sealed class GameScore
    {
        private readonly int matchesToWin;
        private readonly int roundsPerMatch;
        private readonly List<MatchScore> matchList;
        private readonly IReadOnlyList<MatchScore> readOnlyMatchList;

        private EGameResult result;
        private int homeWins;
        private int awayWins;

        public event Action<GameScore> ScoreChanged;

        // Pass ONLY the finalized pre-game room settings into this constructor.
        public GameScore(int matchesToWin, int roundsPerMatch)
        {
            if (matchesToWin < MatchSetting.MatchSettingCatalog.MATCHES_TO_WIN_MIN ||
                matchesToWin > MatchSetting.MatchSettingCatalog.MATCHES_TO_WIN_MAX)
            {
                throw new ArgumentOutOfRangeException(nameof(matchesToWin));
            }

            if (roundsPerMatch < MatchSetting.MatchSettingCatalog.ROUNDS_PER_MATCH_MIN ||
                roundsPerMatch > MatchSetting.MatchSettingCatalog.ROUNDS_PER_MATCH_MAX)
            {
                throw new ArgumentOutOfRangeException(nameof(roundsPerMatch));
            }

            this.matchesToWin = matchesToWin;
            this.roundsPerMatch = roundsPerMatch;
            matchList = new List<MatchScore>(matchesToWin * 2 - 1);
            readOnlyMatchList = matchList.AsReadOnly();

            result = EGameResult.Ongoing;
            homeWins = 0;
            awayWins = 0;
        }

        public int GetMatchesToWin()
        {
            return matchesToWin;
        }

        public int GetRoundsPerMatch()
        {
            return roundsPerMatch;
        }

        public IReadOnlyList<MatchScore> GetMatchList()
        {
            return readOnlyMatchList;
        }

        public EGameResult GetGameResult()
        {
            return result;
        }

        public int GetHomeWins()
        {
            return homeWins;
        }

        public int GetAwayWins()
        {
            return awayWins;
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

        public int GetCurrentMatchNumber()
        {
            return readOnlyMatchList.Count;
        }

        public MatchScore GetCurrentMatch()
        {
            return matchList.Count == 0 ? null : matchList[^1];
        }

        public RoundScore GetCurrentRound()
        {
            MatchScore currentMatch = GetCurrentMatch();
            return currentMatch?.GetCurrentRound();
        }

        public bool IsCompletedGame()
        {
            return result.IsCompleted();
        }

        public int GetMaximumMatchCount()
        {
            return matchesToWin * 2 - 1;
        }

        public bool TryStartNextMatch(ETeam firstTeam)
        {
            if (!firstTeam.IsValid())
            {
                return false;
            }

            if (IsCompletedGame() || matchList.Count >= GetMaximumMatchCount())
            {
                return false;
            }

            MatchScore current = GetCurrentMatch();
            if (current != null &&
                (!current.IsCompletedMatch() || current.GetMatchResult() == EMatchResult.Draw))
            {
                return false;
            }

            matchList.Add(new MatchScore(roundsPerMatch, firstTeam));
            notifyChange();
            return true;
        }

        public bool TryStartNextRound()
        {
            if (IsCompletedGame())
            {
                return false;
            }

            MatchScore current = GetCurrentMatch();
            if (current == null)
            {
                return false;
            }

            if (!current.TryStartNextRound())
            {
                return false;
            }

            notifyChange();
            return true;
        }

        public bool TryRecordScore(ETeam team, EShotResult shotResult)
        {
            if (IsCompletedGame() || !team.IsValid())
            {
                return false;
            }

            MatchScore current = GetCurrentMatch();
            if (current == null || current.IsCompletedMatch())
            {
                return false;
            }

            if (!current.TryRecordScore(team, shotResult, out EMatchResult result))
            {
                return false;
            }

            if (result.IsCompleted() && result != EMatchResult.Draw)
            {
                applyCompletedMatch(current);
            }

            notifyChange();
            return true;
        }

        public bool TryRematch(ETeam firstTeam)
        {
            if (IsCompletedGame() || !firstTeam.IsValid())
            {
                return false;
            }

            MatchScore current = GetCurrentMatch();
            if (current == null || !current.IsCompletedMatch() ||
                current.GetMatchResult() != EMatchResult.Draw)
            {
                return false;
            }

            matchList[^1] = new MatchScore(roundsPerMatch, firstTeam);
            notifyChange();
            return true;
        }

        public bool TryForfeitCurrentMatch(ETeam forfeitingTeam)
        {
            if (IsCompletedGame() || !forfeitingTeam.IsValid())
            {
                return false;
            }

            MatchScore current = GetCurrentMatch();
            if (current == null || !current.TryForfeit(forfeitingTeam))
            {
                return false;
            }

            applyCompletedMatch(current);
            notifyChange();
            return true;
        }

        public bool TryForfeitGame(ETeam forfeitingTeam)
        {
            if (IsCompletedGame() || !forfeitingTeam.IsValid())
            {
                return false;
            }

            MatchScore current = GetCurrentMatch();
            if (current != null && !current.IsCompletedMatch())
            {
                if (!current.TryForfeit(forfeitingTeam))
                {
                    return false;
                }

                applyCompletedMatch(current);
            }

            result = forfeitingTeam == ETeam.Home
                ? EGameResult.HomeForfeit
                : EGameResult.AwayForfeit;

            notifyChange();
            return true;
        }

        private void applyCompletedMatch(MatchScore completedMatch)
        {
            EMatchResult matchResult = completedMatch.GetMatchResult();

            if (matchResult.IsWinFor(ETeam.Home))
            {
                homeWins++;
            }
            else if (matchResult.IsWinFor(ETeam.Away))
            {
                awayWins++;
            }

            if (homeWins >= matchesToWin)
            {
                result = EGameResult.HomeWin;
            }
            else if (awayWins >= matchesToWin)
            {
                result = EGameResult.AwayWin;
            }
            else if (matchList.Count >= GetMaximumMatchCount())
            {
                if (homeWins > awayWins)
                {
                    result = EGameResult.HomeWin;
                }
                else if (awayWins > homeWins)
                {
                    result = EGameResult.AwayWin;
                }
                else
                {
                    throw new Exception($"Invalid game state after {readOnlyMatchList.Count} matches ({homeWins} : {awayWins})");
                }
            }
        }

        private void notifyChange()
        {
            ScoreChanged?.Invoke(this);
        }
    }
}
