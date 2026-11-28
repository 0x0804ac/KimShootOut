using System;
using System.Collections.Generic;

namespace ShootOut.GameRules
{
    // 기본값과 허용 범위를 한 곳에서 정의해 방 생성과 변경 검증이 같은 기준을 따른다.
    public static class GameRuleCatalog
    {
        public const string STRING_TABLE = "GameRules";

        public static readonly GameRuleDefinition<int> sPlayersPerTeam = new GameRuleDefinition<int>(
            1, "PlayersPerTeam", 1, n => n >= 1 && n <= 3, r => r.playersPerTeam,
            (ref GameRuleData r, int n) => r.playersPerTeam = n);

        public static readonly GameRuleDefinition<int> sMatchesToWin = new GameRuleDefinition<int>(
            2, "MatchesToWin", 1, n => n >= 1 && n <= 3, r => r.matchesToWin,
            (ref GameRuleData r, int n) => r.matchesToWin = n);

        public static readonly GameRuleDefinition<int> sItemSelectionTimeLimit = new GameRuleDefinition<int>(
            3, "ItemSelectionTimeLimit", 30, n => n >= 10 && n <= 60 && n % 5 == 0, r => r.itemSelectionTimeLimit,
            (ref GameRuleData r, int n) => r.itemSelectionTimeLimit = n);

        public static readonly GameRuleDefinition<bool> sAllowSpectators = new GameRuleDefinition<bool>(
            4, "AllowSpectators", false, value => true, r => r.allowSpectators,
            (ref GameRuleData r, bool value) => r.allowSpectators = value);

        public static readonly GameRuleDefinition<int> sRoundsPerMatch = new GameRuleDefinition<int>(
            5, "RoundsPerMatch", 5, n => n >= 1 && n <= 10, r => r.roundsPerMatch,
            (ref GameRuleData r, int n) => r.roundsPerMatch = n);

        private static readonly IReadOnlyList<AGameRuleDefinition> sDefinitions = Array.AsReadOnly(
            new AGameRuleDefinition[] { sPlayersPerTeam, sMatchesToWin, sItemSelectionTimeLimit, sAllowSpectators, sRoundsPerMatch });

        public static IReadOnlyList<AGameRuleDefinition> GetDefinitions() => sDefinitions;

        internal static GameRuleData CreateDefaults()
        {
            GameRuleData data = default;
            foreach (AGameRuleDefinition rule in sDefinitions)
            {
                rule.SetDefault(ref data);
            }
            return data;
        }
    }
}
