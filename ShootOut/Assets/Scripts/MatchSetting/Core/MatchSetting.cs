using System;
using System.Collections.Generic;

namespace ShootOut.MatchSetting
{
    public sealed class MatchSetting
    {
        // 불변 스냅숏 항목별 값 (null이 들어있으면 기본값)
        private readonly object[] values;

        private MatchSetting(object[] values)
        {
            this.values = values ?? throw new ArgumentNullException(nameof(values));
        }

        public static MatchSetting CreateDefault()
        {
            int count = MatchSettingCatalog.GetDefinitions().Count;
            return new MatchSetting(new object[count]);
        }

        public int GetDefinitionCount()
        {
            return values.Length;
        }

        public bool TryGetValue<T>(MatchSettingDefinition<T> definition, out T value)
            where T : struct, IComparable<T>
        {
            if (!MatchSettingCatalog.TryGetDefinitionIndex(definition, out int index))
            {
                value = default;
                return false;
            }

            value = getValueAt(index, definition);
            return true;
        }

        public bool TrySetValue<T>(
            MatchSettingDefinition<T> definition,
            T value,
            out MatchSetting result)
            where T : struct, IComparable<T>
        {
            result = this;

            if (!MatchSettingCatalog.TryGetDefinitionIndex(definition, out int index))
            {
                return false;
            }

            if (!definition.IsValid(value))
            {
                return false;
            }

            if (EqualityComparer<T>.Default.Equals(getValueAt(index, definition), value))
            {
                return true;
            }

            object[] nextValues = (object[])values.Clone();
            nextValues[index] =
                EqualityComparer<T>.Default.Equals(value, definition.GetDefaultValue()) ? null : value;
            result = new MatchSetting(nextValues);
            return true;
        }

        private T getValueAt<T>(int index, MatchSettingDefinition<T> definition)
            where T : struct, IComparable<T>
        {
            object selectedValue = values[index];
            return selectedValue == null ? definition.GetDefaultValue() : (T)selectedValue;
        }
    }
}
