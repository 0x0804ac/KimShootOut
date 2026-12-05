using System;

namespace ShootOut.MatchSetting
{
    // 임시 파일 (확정 아님)
    // 방장 id 자료형을 ulong으로 가정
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

        // readonly?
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
/*
방마다 현재 스냅샷 하나를 소유합니다.
변경 요청이 오면 실제 방장인지, 로비인지, 현재 팀 인원과 외부 관전자 수가 변경을 허용하는지 확인합니다.
성공하면 TrySetValue()가 반환한 스냅샷을 현재값으로 교체하고 변경 이벤트를 한 번 발행합니다.
경기 시작 시에는 그 시점의 스냅샷을 경기 로직에 전달합니다.
*/
