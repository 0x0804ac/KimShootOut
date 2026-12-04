using NUnit.Framework;

namespace ShootOut.GameScore.Tests
{
    public sealed class GameScoreTests
    {
        [Test]
        public void FirstRoundAcceptsOnlyTheStartingTeam()
        {
            GameScore game = new GameScore(matchesToWin: 1, roundsPerMatch: 3);
            Assert.That(game.TryStartNextMatch(ETeam.Away), Is.True);
            Assert.That(game.TryRecordScore(ETeam.Away, EShotResult.Goal), Is.False);
            Assert.That(game.TryStartNextRound(), Is.True);
            Assert.That(game.TryStartNextRound(), Is.False);
            Assert.That(game.TryRecordScore(ETeam.Home, EShotResult.Goal), Is.False);
            Assert.That(game.TryRecordScore(ETeam.Away, EShotResult.Ongoing), Is.True);
            Assert.That(game.GetCurrentMatch().GetCompletedShots(ETeam.Away), Is.Zero);
            Assert.That(game.TryRecordScore(ETeam.Away, EShotResult.Goal), Is.True);
            Assert.That(game.GetCurrentMatch().GetScore(ETeam.Away), Is.EqualTo(1));
        }

        [TestCase(1)]
        [TestCase(2)]
        public void DrawReplaysAtSameNumberWithNewStartingTeam(int matchesToWin)
        {
            GameScore game = new GameScore(matchesToWin, roundsPerMatch: 1);
            Assert.That(game.TryStartNextMatch(ETeam.Home), Is.True);
            Assert.That(game.TryStartNextRound(), Is.True);
            Assert.That(game.TryRecordScore(ETeam.Home, EShotResult.NoInput), Is.True);

            // 마지막 슛으로 발생하는 알림에서 이미 확정된 동점을 읽을 수 있어야 한다.
            int notifications = 0;
            EMatchResult observed = EMatchResult.Ongoing;
            game.ScoreChanged += score =>
            {
                notifications++;
                observed = score.GetCurrentMatch().GetMatchResult();
            };
            Assert.That(game.TryRecordScore(ETeam.Away, EShotResult.NoInput), Is.True);
            Assert.That(notifications, Is.EqualTo(1));
            Assert.That(observed, Is.EqualTo(EMatchResult.Draw));
            Assert.That(game.TryStartNextMatch(ETeam.Away), Is.False);
            Assert.That(notifications, Is.EqualTo(1));

            Assert.That(game.TryRematch(ETeam.Away), Is.True);
            Assert.That(game.GetCurrentMatchNumber(), Is.EqualTo(1));
            Assert.That(game.GetCurrentMatch().GetFirstTeam(), Is.EqualTo(ETeam.Away));
            Assert.That(game.GetCurrentMatch().GetCurrentRoundNumber(), Is.Zero);
            Assert.That(game.GetHomeWins(), Is.Zero);
            Assert.That(game.GetAwayWins(), Is.Zero);
            Assert.That(game.GetGameResult(), Is.EqualTo(EGameResult.Ongoing));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void GameForfeitCountsOnlyAnActiveMatch(bool startSecondMatch)
        {
            GameScore game = new GameScore(matchesToWin: 2, roundsPerMatch: 1);
            Assert.That(game.TryStartNextMatch(ETeam.Home), Is.True);
            Assert.That(game.TryForfeitCurrentMatch(ETeam.Home), Is.True);
            if (startSecondMatch)
            {
                Assert.That(game.TryStartNextMatch(ETeam.Away), Is.True);
            }

            Assert.That(game.TryForfeitGame(ETeam.Home), Is.True);
            Assert.That(game.TryForfeitGame(ETeam.Home), Is.False);
            Assert.That(game.GetAwayWins(), Is.EqualTo(startSecondMatch ? 2 : 1));
            Assert.That(game.GetCurrentMatch().GetMatchResult(), Is.EqualTo(EMatchResult.HomeForfeit));
            Assert.That(game.GetGameResult(), Is.EqualTo(EGameResult.HomeForfeit));
        }
    }
}
