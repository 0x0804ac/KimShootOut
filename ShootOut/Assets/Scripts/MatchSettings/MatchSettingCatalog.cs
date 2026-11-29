using System;
using System.Collections.Generic;

namespace ShootOut.MatchSettings
{
    // 기본값과 허용 범위를 한 곳에서 정의해 방 생성과 변경 검증이 같은 기준을 따른다.
    public static class MatchSettingCatalog
    {
        public const string STRING_TABLE = "MatchSettings";

        public static readonly MatchSettingDefinition<int> sPlayersPerTeam = new MatchSettingDefinition<int>(
            1, "PlayersPerTeam", 1, n => n >= 1 && n <= 3, r => r.playersPerTeam,
            (ref MatchSettingData r, int n) => r.playersPerTeam = n);

        public static readonly MatchSettingDefinition<int> sMatchesToWin = new MatchSettingDefinition<int>(
            2, "MatchesToWin", 1, n => n >= 1 && n <= 3, r => r.matchesToWin,
            (ref MatchSettingData r, int n) => r.matchesToWin = n);

        public static readonly MatchSettingDefinition<int> sItemSelectionTimeLimit = new MatchSettingDefinition<int>(
            3, "ItemSelectionTimeLimit", 30, n => n >= 10 && n <= 60 && n % 5 == 0, r => r.itemSelectionTimeLimit,
            (ref MatchSettingData r, int n) => r.itemSelectionTimeLimit = n);

        public static readonly MatchSettingDefinition<bool> sAllowSpectators = new MatchSettingDefinition<bool>(
            4, "AllowSpectators", false, value => true, r => r.allowSpectators,
            (ref MatchSettingData r, bool value) => r.allowSpectators = value);

        public static readonly MatchSettingDefinition<int> sRoundsPerMatch = new MatchSettingDefinition<int>(
            5, "RoundsPerMatch", 5, n => n >= 1 && n <= 10, r => r.roundsPerMatch,
            (ref MatchSettingData r, int n) => r.roundsPerMatch = n);

        private static readonly IReadOnlyList<AMatchSettingDefinition> sDefinitions = Array.AsReadOnly(
            new AMatchSettingDefinition[] { sPlayersPerTeam, sMatchesToWin, sItemSelectionTimeLimit, sAllowSpectators, sRoundsPerMatch });

        public static IReadOnlyList<AMatchSettingDefinition> GetDefinitions() => sDefinitions;

        internal static MatchSettingData CreateDefaults()
        {
            MatchSettingData data = default;
            foreach (AMatchSettingDefinition setting in sDefinitions)
            {
                setting.SetDefault(ref data);
            }
            return data;
        }
    }
}
