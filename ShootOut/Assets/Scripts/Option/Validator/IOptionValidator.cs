namespace ShootOut.Option
{
    public interface IOptionValidator<T>
        where T : IOption
    {
        bool IsValid(T option);
        T Repair(T option);
    }
}
