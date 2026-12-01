using NUnit.Framework;
using ShootOut.Scoring;
using UnityEditor;
using UnityEngine.Localization.Tables;

namespace ShootOut.MatchSettings.Tests
{
    public sealed class MatchSettingTests
    {
        private const long HOST = 1L;
        private const long GUEST = 2L;

        private sealed class Roster : IMatchSettingRoster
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
        public void DefaultsAndLocalizedNamesCoverAllSettings()
        {
            MatchSettingData data = new MatchSetting(new Roster()).GetSnapshot();
            Assert.That(data.playersPerTeam, Is.EqualTo(1));
            Assert.That(data.matchesToWin, Is.EqualTo(1));
            Assert.That(data.itemSelectionTimeLimit, Is.EqualTo(30));
            Assert.That(data.allowSpectators, Is.False);
            Assert.That(data.roundsPerMatch, Is.EqualTo(5));
            foreach (string code in new[] { "ko", "en" })
            {
                StringTable table = AssetDatabase.LoadAssetAtPath<StringTable>($"Assets/Localization/Table/MatchSettings_{code}.asset");
                foreach (AMatchSettingDefinition setting in MatchSettingCatalog.GetDefinitions())
                {
                    Assert.That(table.GetEntry(setting.GetNameKey())?.LocalizedValue, Is.Not.Null.And.Not.Empty);
                }
            }
        }

        [Test]
        public void RejectionsPreserveTheRoomAndDoNotNotify()
        {
            Roster roster = new Roster();
            MatchSetting room = new MatchSetting(roster);
            int changes = 0;
            room.SettingsChanged += snapshot => changes++;
            Assert.That(room.TrySet(GUEST, MatchSettingCatalog.sPlayersPerTeam, 3), Is.EqualTo(EMatchSettingResult.NotHost));
            Assert.That(room.TrySet(HOST, MatchSettingCatalog.sItemSelectionTimeLimit, 12), Is.EqualTo(EMatchSettingResult.InvalidValue));
            Assert.That(room.TrySet(HOST, MatchSettingCatalog.sPlayersPerTeam, 3), Is.EqualTo(EMatchSettingResult.Success));
            roster.away = 3;
            Assert.That(room.TrySet(HOST, MatchSettingCatalog.sPlayersPerTeam, 2), Is.EqualTo(EMatchSettingResult.TeamCapacityExceeded));
            Assert.That(room.TrySet(HOST, MatchSettingCatalog.sAllowSpectators, true), Is.EqualTo(EMatchSettingResult.Success));
            roster.spectators = 1;
            Assert.That(room.TrySet(HOST, MatchSettingCatalog.sAllowSpectators, false), Is.EqualTo(EMatchSettingResult.ExternalSpectatorsPresent));
            Assert.That(room.GetSnapshot().allowSpectators, Is.True);
            Assert.That(room.GetSnapshot().playersPerTeam, Is.EqualTo(3));
            Assert.That(changes, Is.EqualTo(2));
        }

        [Test]
        public void StartLocksSettingsUntilGameEndsAndUsesActualTeamSizes()
        {
            Roster roster = new Roster();
            MatchSetting room = new MatchSetting(roster);
            room.TrySet(HOST, MatchSettingCatalog.sPlayersPerTeam, 3);
            room.TrySet(HOST, MatchSettingCatalog.sMatchesToWin, 2);
            room.TrySet(HOST, MatchSettingCatalog.sRoundsPerMatch, 1);
            roster.away = 2;
            Assert.That(room.TryStartGame(HOST, out _, out _), Is.EqualTo(EMatchSettingResult.InvalidTeams));
            roster.home = 2;
            Assert.That(room.TryStartGame(HOST, out MatchSettingData snapshot, out GameScore score), Is.EqualTo(EMatchSettingResult.Success));
            Assert.That(score.GetTotalMatches(), Is.EqualTo(3));
            Assert.That(room.TryReturnToLobby(), Is.False);
            Assert.That(room.TrySet(HOST, MatchSettingCatalog.sRoundsPerMatch, 5), Is.EqualTo(EMatchSettingResult.GameInProgress));
            Assert.That(score.TryForfeitGame(ETeam.Home), Is.True);
            Assert.That(room.TryReturnToLobby(), Is.True);
            Assert.That(room.TrySet(HOST, MatchSettingCatalog.sRoundsPerMatch, 5), Is.EqualTo(EMatchSettingResult.Success));
            Assert.That(snapshot.roundsPerMatch, Is.EqualTo(1));
        }
    }
}
