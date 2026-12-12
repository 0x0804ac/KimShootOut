namespace ShootOut.Option
{
    public interface IOptionApplier<T>
        where T : IOption
    {
        bool TryApply(T option, out bool changed);
    }
}
