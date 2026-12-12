namespace ShootOut.Option
{
    public interface IOptionStore
    {
        public bool TryLoad(out Option option);
        public bool TrySave(Option option);
    }
}
