using System;
using System.Collections.Generic;

namespace ShootOut.GameScore
{
    // 송신 시점의 점수 기록 복사본
    [Serializable]
    public sealed class GameScoreSnapshot
    {
        public long gameId;
        public long revision;
        public int currentMatchAttempt;

        public int matchesToWin;
        public int roundsPerMatch;
        public int homeWins;
        public int awayWins;
        public EGameResult result;
        public List<MatchSnapshot> matches;

        // 매치는 진행 순서대로 담는다. 마지막 항목이 현재 또는 마지막으로 종료된 매치다.
        public static GameScoreSnapshot Capture(
            GameScore game, long gameId, long revision, int currentMatchAttempt)
        {
            IReadOnlyList<MatchScore> source = game.GetMatchList();

            GameScoreSnapshot snapshot = new GameScoreSnapshot
            {
                gameId = gameId,
                revision = revision,
                currentMatchAttempt = currentMatchAttempt,
                matchesToWin = game.GetMatchesToWin(),
                roundsPerMatch = game.GetRoundsPerMatch(),
                homeWins = game.GetHomeWins(),
                awayWins = game.GetAwayWins(),
                result = game.GetGameResult(),
                matches = new List<MatchSnapshot>(source.Count)
            };

            foreach (MatchScore match in source)
            {
                snapshot.matches.Add(captureMatch(match));
            }

            return snapshot;
        }

        private static MatchSnapshot captureMatch(MatchScore match)
        {
            IReadOnlyList<RoundScore> source = match.GetRoundList();

            MatchSnapshot snapshot = new MatchSnapshot
            {
                firstTeam = match.GetFirstTeam(),
                result = match.GetMatchResult(),
                homeScore = match.GetHomeScore(),
                awayScore = match.GetAwayScore(),
                homeCompletedShots = match.GetHomeCompletedShots(),
                awayCompletedShots = match.GetAwayCompletedShots(),
                rounds = new List<RoundSnapshot>(source.Count)
            };

            foreach (RoundScore round in source)
            {
                snapshot.rounds.Add(new RoundSnapshot
                {
                    roundNumber = round.GetRoundNumber(),
                    home = round.GetHomeResult(),
                    away = round.GetAwayResult()
                });
            }

            return snapshot;
        }

        [Serializable]
        public sealed class MatchSnapshot
        {
            public ETeam firstTeam;
            public EMatchResult result;
            public int homeScore;
            public int awayScore;
            public int homeCompletedShots;
            public int awayCompletedShots;
            public List<RoundSnapshot> rounds;
        }

        [Serializable]
        public struct RoundSnapshot
        {
            public int roundNumber;
            public EShotResult home;
            public EShotResult away;
        }
    }
}
