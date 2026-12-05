using System;

namespace ShootOut.MatchSetting
{
    public sealed class MatchSettingDefinition<T> : IMatchSettingDefinition
        where T : struct, IComparable<T>
    {
        private readonly int id;
        private readonly string labelKey; // Localization string table key
        private readonly EMatchSettingValueType valueType;
        private readonly T defaultValue;
        private readonly Func<T, bool> validator;

        internal MatchSettingDefinition(
            int id,
            string labelKey,
            EMatchSettingValueType valueType,
            T defaultValue,
            Func<T, bool> validator)
        {
            if (id < 0)
            {
                throw new ArgumentOutOfRangeException("Id must be non-negative:", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(labelKey))
            {
                throw new ArgumentException("Invalid label key:", nameof(labelKey));
            }

            if (validator == null)
            {
                throw new ArgumentNullException(nameof(validator));
            }

            if (!validator(defaultValue))
            {
                throw new ArgumentException("Invalid default value:", nameof(defaultValue));
            }

            this.id = id;
            this.labelKey = labelKey;
            this.valueType = valueType;
            this.defaultValue = defaultValue;
            this.validator = validator;
        }

        public int GetId()
        {
            return id;
        }

        public string GetLabelKey()
        {
            return labelKey;
        }

        public EMatchSettingValueType GetValueType()
        {
            return valueType;
        }

        public T GetDefaultValue()
        {
            return defaultValue;
        }

        public bool IsValid(T value)
        {
            return validator(value);
        }
    }

    public static class MatchSettingDefinition
    {
        public static MatchSettingDefinition<int> Int(
            int id,
            string labelKey,
            int defaultValue,
            Func<int, bool> validator)
        {
            return new MatchSettingDefinition<int>(
                id,
                labelKey,
                EMatchSettingValueType.Int,
                defaultValue,
                validator);
        }

        public static MatchSettingDefinition<float> Float(
            int id,
            string labelKey,
            float defaultValue,
            Func<float, bool> validator)
        {
            return new MatchSettingDefinition<float>(
                id,
                labelKey,
                EMatchSettingValueType.Float,
                defaultValue,
                validator);
        }

        public static MatchSettingDefinition<bool> Bool(
            int id,
            string labelKey,
            bool defaultValue,
            Func<bool, bool> validator)
        {
            return new MatchSettingDefinition<bool>(
                id,
                labelKey,
                EMatchSettingValueType.Bool,
                defaultValue,
                static value => true);
        }
    }
}
