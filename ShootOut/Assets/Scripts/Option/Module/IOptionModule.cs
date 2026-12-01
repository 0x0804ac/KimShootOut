namespace ShootOut.Option
{
    // 전체 OptionData 대신 해당 Option만 가져올 수 있도록 개선할 수 있다.
    public interface IOptionModule
    {
        // 검증
        bool Validate(OptionData data);

        // 적용
        void Apply(OptionData data);

        //기본값 적용
        void ApplyDefault(OptionData data);
    }
}
