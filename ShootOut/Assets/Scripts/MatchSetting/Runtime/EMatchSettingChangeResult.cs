namespace ShootOut.MatchSetting
{
    // 임시 파일 (확정 아님)
    public enum EMatchSettingChangeResult
    {
        Success,
        Unchanged,
        NotHost,
        GameInProgress,
        UnknownSetting,
        ValueTypeMismatch,
        InvalidValue
    }
}
