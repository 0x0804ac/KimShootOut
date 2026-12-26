using System;

namespace ShootOut.Option
{
    [Serializable]
    public sealed class ControlOption : IOption
    {
        public ControlBinding[] bindings;

        public ControlOption()
        {
            bindings = null; // 유효하지 않은 값
        }

        public ControlOption(ControlOption original)
        {
            bindings = original.bindings == null
                ? null
                : Array.ConvertAll(
                    original.bindings,
                    binding => binding == null ? null : new ControlBinding(binding));
        }

        internal bool ValueEquals(ControlOption other)
        {
            if (other?.bindings == null ||
                bindings.Length != other.bindings.Length)
            {
                return false;
            }

            for (int i = 0; i < bindings.Length; i++)
            {
                if (!bindings[i].ValueEquals(other.bindings[i]))
                {
                    return false;
                }
            }

            return true;
        }
    }

    [Serializable]
    public sealed class ControlBinding
    {
        public string id;
        public string action;
        public string path;
        public bool isDefault;

        internal ControlBinding()
        {
            //
        }

        public ControlBinding(string id, string action, string path, bool isDefault)
        {
            this.id = id;
            this.action = action;
            this.path = path;
            this.isDefault = isDefault;
        }

        public ControlBinding(ControlBinding original)
        {
            id = original.id;
            action = original.action;
            path = original.path;
            isDefault = original.isDefault;
        }

        internal bool ValueEquals(ControlBinding other)
        {
            return other != null &&
                id == other.id &&
                action == other.action &&
                path == other.path &&
                isDefault == other.isDefault;
        }
    }
}
