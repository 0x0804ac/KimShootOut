using System;
using System.Collections.Generic;
using ShootOut.Scoring;

namespace ShootOut.GameRules
{
    public enum EGameRuleResult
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
    public sealed class GameRule
    {
        private readonly IGameRuleRoster roster;
        private GameRuleData current;
        private GameScore activeGame;

        public event Action<GameRuleData> RulesChanged;

        public GameRule(IGameRuleRoster roster)
        {
            this.roster = roster ?? throw new ArgumentNullException(nameof(roster));
            current = GameRuleCatalog.CreateDefaults();
        }

        // 뒤늦게 입장한 참가자와 경기 로직에는 독립적인 값 복사본을 전달한다.
        public GameRuleData GetSnapshot() => current;

        // senderId는 방의 네트워크 계층에서 식별한 발신자다.
        public EGameRuleResult TrySet<T>(string senderId, GameRuleDefinition<T> definition, T value) where T : struct
        {
            EGameRuleResult access = checkAccess(senderId);
            if (access != EGameRuleResult.Success)
            {
                return access;
            }

            if (definition == null || !definition.IsValid(value))
            {
                return EGameRuleResult.InvalidValue;
            }

            if (EqualityComparer<T>.Default.Equals(definition.GetValue(current), value))
            {
                return EGameRuleResult.Success;
            }

            GameRuleData next = current;
            definition.SetValue(ref next, value);
            if (next.playersPerTeam < current.playersPerTeam &&
                Math.Max(roster.GetHomePlayerCount(), roster.GetAwayPlayerCount()) > next.playersPerTeam)
            {
                return EGameRuleResult.TeamCapacityExceeded;
            }

            if (current.allowSpectators && !next.allowSpectators && roster.GetExternalSpectatorCount() > 0)
            {
                return EGameRuleResult.ExternalSpectatorsPresent;
            }

            current = next;
            RulesChanged?.Invoke(next);
            return EGameRuleResult.Success;
        }

        // 경기 시작과 규칙 잠금을 함께 처리해 동점 재매치에도 같은 승수와 라운드 수를 사용한다.
        public EGameRuleResult TryStartGame(string senderId, out GameRuleData snapshot, out GameScore score)
        {
            snapshot = default;
            score = null;
            EGameRuleResult access = checkAccess(senderId);
            if (access != EGameRuleResult.Success)
            {
                return access;
            }

            int home = roster.GetHomePlayerCount();
            if (home < 1 || home > current.playersPerTeam || home != roster.GetAwayPlayerCount())
            {
                return EGameRuleResult.InvalidTeams;
            }

            snapshot = current;
            score = new GameScore(2 * snapshot.matchesToWin - 1, snapshot.roundsPerMatch);
            activeGame = score;
            return EGameRuleResult.Success;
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

        private EGameRuleResult checkAccess(string senderId)
        {
            if (string.IsNullOrEmpty(senderId) || !roster.IsHost(senderId))
            {
                return EGameRuleResult.NotHost;
            }

            return activeGame == null ? EGameRuleResult.Success : EGameRuleResult.GameInProgress;
        }
    }
}
