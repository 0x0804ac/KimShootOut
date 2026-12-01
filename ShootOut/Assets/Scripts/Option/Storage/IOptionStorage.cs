namespace ShootOut.Option
{
    public interface IOptionStorage
    {
        void Save(OptionData data);
        OptionData Load();
        bool Exists();
    }
}
