using System;
using System.Collections.Generic;

namespace ShootOut.MatchSetting
{
    public static class MatchSettingCatalog
    {
        // 상수값 다른 곳으로 옮기면 좋을까?
        public const int MATCHES_TO_WIN_MIN = 1;
        public const int MATCHES_TO_WIN_MAX = 3;
        public const int ROUNDS_PER_MATCH_MIN = 1;
        public const int ROUNDS_PER_MATCH_MAX = 10;
        public const int SELECTION_TIME_LIMIT_MIN = 5;
        public const int SELECTION_TIME_LIMIT_MAX = 60;
        public const int SELECTION_TIME_LIMIT_STEP = 5;

        private static readonly IReadOnlyList<IMatchSettingDefinition> sDefinitions;

        static MatchSettingCatalog()
        {
            // 항목 추가 시 id와 순서(index)를 같게 할 것
            sDefinitions = new List<IMatchSettingDefinition>
            {
                MatchSettingDefinition.Int(
                    0,
                    "MatchesToWin",
                    1,
                    value => value >= MATCHES_TO_WIN_MIN && value <= MATCHES_TO_WIN_MAX),
                MatchSettingDefinition.Int(
                    1,
                    "RoundsPerMatch",
                    5,
                    value => value >= ROUNDS_PER_MATCH_MIN && value <= ROUNDS_PER_MATCH_MAX),
                MatchSettingDefinition.Int(
                    2,
                    "SelectionTimeLimit", // 조작 선택 시간, 포지션 선택 시간 모두 해당
                    30,
                    value => value >= SELECTION_TIME_LIMIT_MIN && value <= SELECTION_TIME_LIMIT_MAX &&
                        value % SELECTION_TIME_LIMIT_STEP == 0)
            }.AsReadOnly();

            validateId();
        }

        public static IReadOnlyList<IMatchSettingDefinition> GetDefinitions()
        {
            return sDefinitions;
        }

        public static bool TryGetDefinition(
            int id,
            out IMatchSettingDefinition definition)
        {
            if (id >= 0 && id < sDefinitions.Count)
            {
                definition = sDefinitions[id];
                return true;
            }

            definition = null;
            return false;
        }

        public static bool TryGetDefinition<T>(
            int id,
            out MatchSettingDefinition<T> definition)
            where T : struct, IComparable<T>
        {
            if (TryGetDefinition(id, out IMatchSettingDefinition entry)
                && entry is MatchSettingDefinition<T> typedDefinition)
            {
                definition = typedDefinition;
                return true;
            }

            definition = null;
            return false;
        }

        internal static bool TryGetDefinitionIndex(
            IMatchSettingDefinition definition,
            out int index)
        {
            index = -1;
            if (definition == null)
            {
                return false;
            }

            int id = definition.GetId();
            if (id < 0 || id >= sDefinitions.Count)
            {
                return false;
            }

            // 초기화 시 ID와 인덱스가 일치하는지 검증한다.
            if (!ReferenceEquals(sDefinitions[id], definition))
            {
                return false;
            }

            index = id;
            return true;
        }

        private static void validateId()
        {
            for (int i = 0; i < sDefinitions.Count; i++)
            {
                if (sDefinitions[i].GetId() != i)
                {
                    throw new Exception($"Invalid definition id {sDefinitions[i].GetId()} at index {i}");
                }
            }
        }
    }
}
