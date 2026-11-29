using System;

namespace ShootOut.MatchSettings
{
    internal delegate void MatchSettingSetter<T>(ref MatchSettingData data, T value);

    // 같은 정의를 로비, 경기, 현지화에서 참조한다. 숫자 ID는 표시 순서와 독립적이다.
    public abstract class AMatchSettingDefinition
    {
        private readonly int id;
        private readonly string nameKey;

        internal AMatchSettingDefinition(int id, string nameKey)
        {
            this.id = id;
            this.nameKey = nameKey;
        }

        public int GetId() => id;
        public string GetNameKey() => nameKey;
        public abstract Type GetValueType();
        internal abstract void SetDefault(ref MatchSettingData data);
    }

    public sealed class MatchSettingDefinition<T> : AMatchSettingDefinition where T : struct
    {
        private readonly T defaultValue;
        private readonly Func<T, bool> validate;
        private readonly Func<MatchSettingData, T> read;
        private readonly MatchSettingSetter<T> write;

        internal MatchSettingDefinition(int id, string nameKey, T defaultValue, Func<T, bool> validate,
            Func<MatchSettingData, T> read, MatchSettingSetter<T> write) : base(id, nameKey)
        {
            if (typeof(T) != typeof(int) && typeof(T) != typeof(float) && typeof(T) != typeof(bool))
            {
                throw new NotSupportedException(typeof(T).Name);
            }

            if (!validate(defaultValue))
            {
                throw new ArgumentOutOfRangeException(nameof(defaultValue));
            }

            this.defaultValue = defaultValue;
            this.validate = validate;
            this.read = read;
            this.write = write;
        }

        public override Type GetValueType() => typeof(T);
        public T GetDefaultValue() => defaultValue;
        public bool IsValid(T value) => validate(value);
        public T GetValue(MatchSettingData data) => read(data);
        internal void SetValue(ref MatchSettingData data, T value) => write(ref data, value);
        internal override void SetDefault(ref MatchSettingData data) => write(ref data, defaultValue);
    }
}
