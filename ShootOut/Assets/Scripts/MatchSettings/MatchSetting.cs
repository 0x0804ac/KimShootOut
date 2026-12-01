using System;
using System.Collections.Generic;
using ShootOut.Scoring;

namespace ShootOut.MatchSettings
{
    public enum EMatchSettingResult
    {
        Success,
        NotHost,
        GameInProgress,
        InvalidValue,
        TeamCapacityExceeded,
        ExternalSpectatorsPresent,
        InvalidTeams
    }

    // 방의 권한을 가진 호스트에서 하나씩 생성한다. 참가자 변경과 규칙 요청을 같은 방 스레드에서 처리한다.
    public sealed class MatchSetting
    {
        private readonly IMatchSettingRoster roster;
        private MatchSettingData current;
        private GameScore activeGame;

        public event Action<MatchSettingData> SettingsChanged;

        public MatchSetting(IMatchSettingRoster roster)
        {
            this.roster = roster ?? throw new ArgumentNullException(nameof(roster));
            current = MatchSettingCatalog.CreateDefaults();
        }

        // 뒤늦게 입장한 참가자와 경기 로직에는 독립적인 값 복사본을 전달한다.
        public MatchSettingData GetSnapshot()
        {
            return current;
        }

        // senderId는 방의 네트워크 계층에서 식별한 발신자다.
        public EMatchSettingResult TrySet<T>(long senderId, MatchSettingDefinition<T> definition, T value) where T : struct
        {
            EMatchSettingResult access = checkAccess(senderId);
            if (access != EMatchSettingResult.Success)
            {
                return access;
            }

            if (definition == null || !definition.IsValid(value))
            {
                return EMatchSettingResult.InvalidValue;
            }

            if (EqualityComparer<T>.Default.Equals(definition.GetValue(current), value))
            {
                return EMatchSettingResult.Success;
            }

            MatchSettingData next = current;
            definition.SetValue(ref next, value);
            if (next.playersPerTeam < current.playersPerTeam &&
                Math.Max(roster.GetHomePlayerCount(), roster.GetAwayPlayerCount()) > next.playersPerTeam)
            {
                return EMatchSettingResult.TeamCapacityExceeded;
            }

            if (current.allowSpectators && !next.allowSpectators && roster.GetExternalSpectatorCount() > 0)
            {
                return EMatchSettingResult.ExternalSpectatorsPresent;
            }

            current = next;
            SettingsChanged?.Invoke(next);
            return EMatchSettingResult.Success;
        }

        // 경기가 시작되면 매치 설정을 바꿀 수 없다.
        public EMatchSettingResult TryStartGame(long senderId, out MatchSettingData snapshot, out GameScore score)
        {
            snapshot = default;
            score = null;
            EMatchSettingResult access = checkAccess(senderId);
            if (access != EMatchSettingResult.Success)
            {
                return access;
            }

            int home = roster.GetHomePlayerCount();
            if (home < 1 || home > current.playersPerTeam || home != roster.GetAwayPlayerCount())
            {
                return EMatchSettingResult.InvalidTeams;
            }

            snapshot = current;
            score = new GameScore(2 * snapshot.matchesToWin - 1, snapshot.roundsPerMatch);
            activeGame = score;
            return EMatchSettingResult.Success;
        }

        public bool TryReturnToLobby()
        {
            if (activeGame == null || activeGame.GetResult() == EGameResult.Ongoing)
            {
                return false;
            }

            activeGame = null;
            return true;
        }

        private EMatchSettingResult checkAccess(long senderId)
        {
            if (/*유효하지 않은 senderId || */!roster.IsHost(senderId))
            {
                return EMatchSettingResult.NotHost;
            }

            return activeGame == null ? EMatchSettingResult.Success : EMatchSettingResult.GameInProgress;
        }
    }
}
