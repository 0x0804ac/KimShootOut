namespace ShootOut.MatchSettings
{
    // 방의 권한 있는 참가자 목록. 팀 인원에는 팀 내 관전 포지션도 포함한다.
    public interface IMatchSettingRoster
    {
        bool IsHost(long playerId);
        int GetHomePlayerCount();
        int GetAwayPlayerCount();
        int GetExternalSpectatorCount();
    }
}
