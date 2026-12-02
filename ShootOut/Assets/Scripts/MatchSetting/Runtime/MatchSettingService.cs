using System;

namespace ShootOut.MatchSetting
{
    // 방장 id 자료형을 ulong으로 가정하고 작성
    public sealed class MatchSettingService
    {
        private readonly Func<ulong> getHostPlayerId;

        private MatchSetting currentSetting;
        private ulong version;
        private bool isGameInProgress;

        public MatchSettingService(Func<ulong> getHostPlayerId)
        {
            this.getHostPlayerId = getHostPlayerId
                ?? throw new ArgumentNullException(nameof(getHostPlayerId));

            currentSetting = MatchSetting.CreateDefault();
        }

        public MatchSetting GetCurrentSetting()
        {
            return currentSetting;
        }

        public ulong GetVersion()
        {
            return version;
        }

        public bool CanEdit(ulong playerId)
        {
            return !isGameInProgress && playerId == getHostPlayerId();
        }

        public EMatchSettingChangeResult TryChangeSetting<T>(
            ulong senderPlayerId,
            int settingId,
            T requestedValue)
            where T : struct, IComparable<T>
        {
            if (senderPlayerId != getHostPlayerId())
            {
                return EMatchSettingChangeResult.NotHost;
            }

            if (isGameInProgress)
            {
                return EMatchSettingChangeResult.GameInProgress;
            }

            if (!MatchSettingCatalog.TryGetDefinition(
                settingId, out IMatchSettingDefinition entry))
            {
                return EMatchSettingChangeResult.UnknownSetting;
            }

            if (entry is not MatchSettingDefinition<T> definition)
            {
                return EMatchSettingChangeResult.ValueTypeMismatch;
            }

            if (!currentSetting.TrySetValue(definition, requestedValue, out MatchSetting nextSetting))
            {
                return EMatchSettingChangeResult.InvalidValue;
            }

            if (ReferenceEquals(currentSetting, nextSetting))
            {
                return EMatchSettingChangeResult.Unchanged;
            }

            currentSetting = nextSetting;
            version++;

            return EMatchSettingChangeResult.Success;
        }

        public bool TryStartGame(ulong senderPlayerId, out MatchSetting gameSetting)
        {
            gameSetting = null;

            if (!CanEdit(senderPlayerId))
            {
                return false;
            }

            isGameInProgress = true;
            gameSetting = currentSetting;
            return true;
        }

        internal void ReturnToLobby()
        {
            isGameInProgress = false;
        }
    }
}
