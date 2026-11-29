using System;

namespace ShootOut.MatchSettings
{
    // 전체 동기화용 값 복사본. 수신자가 필드를 변경해도 방이나 경기의 원본은 바뀌지 않는다.
    [Serializable]
    public struct MatchSettingData
    {
        public int playersPerTeam;
        public int matchesToWin;
        public int itemSelectionTimeLimit;
        public bool allowSpectators;
        public int roundsPerMatch;
    }
}
