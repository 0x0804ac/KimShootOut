using System;
using NUnit.Framework;

namespace ShootOut.Scoring.Tests
{
    public sealed class GameScoreTests
    {
        [TestCase(0, 1)]
        [TestCase(2, 1)]
        [TestCase(3, 0)]
        public void RejectsInvalidFormat(int matches, int rounds)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new GameScore(matches, rounds));
        }

        [Test]
        public void TieReplaysSameSlotAndRejectsOldShot()
        {
            GameScore game = new GameScore(1, 1);
            Assert.That(game.TryStartMatch(ETeam.Away, out MatchScore old), Is.True);
            Assert.That(game.TryBeginShot(old, 0, ETeam.Home), Is.False);
            game.TryCompleteShot(old, 0, ETeam.Away, EShotResult.NoInput);
            Assert.That(game.TryCompleteShot(old, 0, ETeam.Home, EShotResult.NoInput), Is.EqualTo(EShotRecordResult.ReplayRequired));
            Assert.That(game.TryStartMatch(ETeam.Home, out MatchScore replay), Is.True);
            Assert.That(game.TryBeginShot(old, 0, ETeam.Home), Is.False);
            Assert.That(game.GetMatchCount(), Is.EqualTo(1));
            Assert.That(replay.GetRoundScore(0).home, Is.EqualTo(EShotResult.Pending));
            Assert.That(game.GetWins(ETeam.Away), Is.Zero);
        }

        [TestCase(EShotResult.Saved)]
        [TestCase(EShotResult.Missed)]
        [TestCase(EShotResult.TimeOut)]
        public void ChecksVictoryAfterEachShot(EShotResult failure)
        {
            GameScore game = new GameScore(1, 3);
            game.TryStartMatch(ETeam.Away, out MatchScore match);
            for (int i = 0; i < 2; i++)
            {
                Assert.That(game.TryBeginShot(match, i, ETeam.Away), Is.True);
                game.TryCompleteShot(match, i, ETeam.Away, failure);
                game.TryBeginShot(match, i, ETeam.Home);
                game.TryCompleteShot(match, i, ETeam.Home, EShotResult.Goal);
            }

            Assert.That(game.GetResult(), Is.EqualTo(EGameResult.HomeWin));
            Assert.That(match.GetCompletedShots(ETeam.Away), Is.EqualTo(2));
            Assert.That(match.GetScore(ETeam.Home), Is.EqualTo(2));
            Assert.That(match.GetRoundScore(2).away, Is.EqualTo(EShotResult.Pending));
            Assert.That(game.TryCompleteShot(match, 1, ETeam.Home, EShotResult.Goal), Is.EqualTo(EShotRecordResult.Rejected));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void GameForfeitCountsOnlyAnActiveMatch(bool startNext)
        {
            GameScore game = new GameScore(3, 1);
            game.TryStartMatch(ETeam.Home, out MatchScore first);
            game.TryForfeitMatch(first, ETeam.Home);
            if (startNext)
            {
                game.TryStartMatch(ETeam.Away, out _);
            }

            int changes = 0;
            game.ScoreChanged += () => changes++;
            Assert.That(game.TryForfeitGame(ETeam.Home), Is.True);
            Assert.That(game.TryForfeitGame(ETeam.Home), Is.False);
            Assert.That(game.GetWins(ETeam.Away), Is.EqualTo(startNext ? 2 : 1));
            Assert.That(game.GetResult(), Is.EqualTo(EGameResult.HomeForfeit));
            Assert.That(game.GetMatchScore(game.GetMatchCount() - 1).GetResult(), Is.EqualTo(EMatchResult.HomeForfeit));
            Assert.That(changes, Is.EqualTo(1));
        }
    }
}
