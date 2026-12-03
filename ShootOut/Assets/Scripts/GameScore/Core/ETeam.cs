namespace ShootOut.GameScore
{
    // 구분용 명칭으로, 양 팀의 실질적 차이는 없음
    public enum ETeam
    {
        Home = 0,
        Away = 1
    }

    public static class TeamExtensions
    {
        public static bool IsValid(this ETeam team)
        {
            return team == ETeam.Home || team == ETeam.Away;
        }
    }
}
