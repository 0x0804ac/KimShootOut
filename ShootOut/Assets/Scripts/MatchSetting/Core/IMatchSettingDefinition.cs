namespace ShootOut.MatchSetting
{
    public interface IMatchSettingDefinition
    {
        int GetId();
        EMatchSettingValueType GetValueType();
        string GetLabelKey();
    }
}
