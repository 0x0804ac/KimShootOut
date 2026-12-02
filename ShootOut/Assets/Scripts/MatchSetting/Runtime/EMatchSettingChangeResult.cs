namespace ShootOut.MatchSetting
{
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
