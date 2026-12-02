using System;
using System.Collections.Generic;

namespace ShootOut.MatchSetting
{
    public sealed class MatchSetting
    {
        // 항목별 값 (null이면 기본값)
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
            int id = definition.GetId();
            if (id >= 0 && id < values.Length && values[id] is T typed)
            {
                value = typed;
                return true;
            }

            value = default;
            return false;
        }

        public T GetValue<T>(MatchSettingDefinition<T> definition)
            where T : struct, IComparable<T>
        {
            if (TryGetValue(definition, out T value))
            {
                return value;
            }

            throw new InvalidOperationException($"Invalid id or type: {definition.GetId()}, {typeof(T).Name}");
        }

        public bool TrySetValue<T>(
            MatchSettingDefinition<T> definition,
            T value,
            out MatchSetting result)
            where T : struct, IComparable<T>
        {
            int index = getDefinitionIndex(definition);
            result = this;

            if (!definition.IsValid(value))
            {
                return false;
            }

            T currentValue = getValueAt(index, definition);
            if (EqualityComparer<T>.Default.Equals(currentValue, value))
            {
                return true;
            }

            // 기존 스냅샷을 참조하는 경기나 UI에 영향을 주지 않도록 복사 후 변경한다.
            object[] nextValues = (object[])values.Clone();
            nextValues[index] = Equals(value, definition.GetDefaultValue()) ? null : value;

            result = new MatchSetting(nextValues);
            return true;
        }

        public bool SetValue<T>(MatchSettingDefinition<T> definition, T value)
            where T : struct, IComparable<T>
        {
            if (!TrySetValue(definition, value, out MatchSetting nextSetting))
            {
                throw new ArgumentException($"Invalid value: {value}", nameof(value));
            }

            return !Equals(nextSetting);
        }

        private T getValueAt<T>(int index, MatchSettingDefinition<T> definition)
            where T : struct, IComparable<T>
        {
            object selectedValue = values[index];
            return selectedValue == null ? (T)definition.GetDefaultValue() : (T)selectedValue;
        }

        private static int getDefinitionIndex<T>(MatchSettingDefinition<T> definition)
            where T : struct, IComparable<T>
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            IReadOnlyList<IMatchSettingDefinition> definitions = MatchSettingCatalog.GetDefinitions();
            for (int index = 0; index < definitions.Count; index++)
            {
                if (ReferenceEquals(definitions[index], definition))
                {
                    return index;
                }
            }

            throw new ArgumentException("Undefined MatchSettingDefinition:", nameof(definition));
        }

        public bool Equals(MatchSetting other)
        {
            if (ReferenceEquals(values, other.values))
            {
                return true;
            }

            if (values.Length != other.values.Length)
            {
                return false;
            }

            for (int i = 0; i < values.Length; i++)
            {
                if (!Equals(values[i], other.values[i]))
                {
                    return false;
                }
            }

            return true;
        }
        /*
        internal object GetBoxed(int index)
        {
            return values[index];
        }
        */
    }
}
