using UnityEngine;

namespace ShootOut.Core
{
    public readonly struct GameSetting
    {
        public const int MaxPlayers = 6;

        private static GameSetting nextMatch;
        private readonly int stageIndex;

        public GameSetting(int stageIndex)
        {
            this.stageIndex = stageIndex;
        }

        public int GetStageIndex()
        {
            return stageIndex;
        }

        public static void SelectSinglePlayStage(int stageIndex)
        {
            nextMatch = new GameSetting(stageIndex);
        }

        public static GameSetting TakeSinglePlay()
        {
            GameSetting setting = nextMatch;
            nextMatch = default;
            return setting;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            nextMatch = default;
        }
    }
}
