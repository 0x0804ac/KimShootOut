using NUnit.Framework;
using ShootOut.Scoring;
using UnityEditor;
using UnityEngine.Localization.Tables;

namespace ShootOut.GameRules.Tests
{
    public sealed class GameRuleTests
    {
        private const long HOST = 1L;
        private const long GUEST = 2L;

        private sealed class Roster : IGameRuleRoster
        {
            public int home = 1;
            public int away = 1;
            public int spectators;

            public bool IsHost(long id)
            {
                return id == HOST;
            }

            public int GetHomePlayerCount()
            {
                return home;
            }

            public int GetAwayPlayerCount()
            {
                return away;
            }

            public int GetExternalSpectatorCount()
            {
                return spectators;
            }
        }

        [Test]
        public void DefaultsAndLocalizedNamesCoverAllRules()
        {
            GameRuleData data = new GameRule(new Roster()).GetSnapshot();
            Assert.That(data.playersPerTeam, Is.EqualTo(1));
            Assert.That(data.matchesToWin, Is.EqualTo(1));
            Assert.That(data.itemSelectionTimeLimit, Is.EqualTo(30));
            Assert.That(data.allowSpectators, Is.False);
            Assert.That(data.roundsPerMatch, Is.EqualTo(5));
            foreach (string code in new[] { "ko", "en" })
            {
                StringTable table = AssetDatabase.LoadAssetAtPath<StringTable>($"Assets/Localization/GameRules_{code}.asset");
                foreach (AGameRuleDefinition rule in GameRuleCatalog.GetDefinitions())
                {
                    Assert.That(table.GetEntry(rule.GetNameKey())?.LocalizedValue, Is.Not.Null.And.Not.Empty);
                }
            }
        }

        [Test]
        public void RejectionsPreserveTheRoomAndDoNotNotify()
        {
            Roster roster = new Roster();
            GameRule room = new GameRule(roster);
            int changes = 0;
            room.RulesChanged += snapshot => changes++;
            Assert.That(room.TrySet(GUEST, GameRuleCatalog.sPlayersPerTeam, 3), Is.EqualTo(EGameRuleResult.NotHost));
            Assert.That(room.TrySet(HOST, GameRuleCatalog.sItemSelectionTimeLimit, 12), Is.EqualTo(EGameRuleResult.InvalidValue));
            Assert.That(room.TrySet(HOST, GameRuleCatalog.sPlayersPerTeam, 3), Is.EqualTo(EGameRuleResult.Success));
            roster.away = 3;
            Assert.That(room.TrySet(HOST, GameRuleCatalog.sPlayersPerTeam, 2), Is.EqualTo(EGameRuleResult.TeamCapacityExceeded));
            Assert.That(room.TrySet(HOST, GameRuleCatalog.sAllowSpectators, true), Is.EqualTo(EGameRuleResult.Success));
            roster.spectators = 1;
            Assert.That(room.TrySet(HOST, GameRuleCatalog.sAllowSpectators, false), Is.EqualTo(EGameRuleResult.ExternalSpectatorsPresent));
            Assert.That(room.GetSnapshot().allowSpectators, Is.True);
            Assert.That(room.GetSnapshot().playersPerTeam, Is.EqualTo(3));
            Assert.That(changes, Is.EqualTo(2));
        }

        [Test]
        public void StartLocksRulesUntilGameEndsAndUsesActualTeamSizes()
        {
            Roster roster = new Roster();
            GameRule room = new GameRule(roster);
            room.TrySet(HOST, GameRuleCatalog.sPlayersPerTeam, 3);
            room.TrySet(HOST, GameRuleCatalog.sMatchesToWin, 2);
            room.TrySet(HOST, GameRuleCatalog.sRoundsPerMatch, 1);
            roster.away = 2;
            Assert.That(room.TryStartGame(HOST, out _, out _), Is.EqualTo(EGameRuleResult.InvalidTeams));
            roster.home = 2;
            Assert.That(room.TryStartGame(HOST, out GameRuleData snapshot, out GameScore score), Is.EqualTo(EGameRuleResult.Success));
            Assert.That(score.GetTotalMatches(), Is.EqualTo(3));
            Assert.That(room.TryReturnToLobby(), Is.False);
            Assert.That(room.TrySet(HOST, GameRuleCatalog.sRoundsPerMatch, 5), Is.EqualTo(EGameRuleResult.GameInProgress));
            Assert.That(score.TryForfeitGame(ETeam.Home), Is.True);
            Assert.That(room.TryReturnToLobby(), Is.True);
            Assert.That(room.TrySet(HOST, GameRuleCatalog.sRoundsPerMatch, 5), Is.EqualTo(EGameRuleResult.Success));
            Assert.That(snapshot.roundsPerMatch, Is.EqualTo(1));
        }
    }
}
