namespace ShootOut.Option
{
    public interface IOptionStore
    {
        public bool TryLoad(out Option option, Option current = null);
        public bool TrySave(Option option);
    }
}
