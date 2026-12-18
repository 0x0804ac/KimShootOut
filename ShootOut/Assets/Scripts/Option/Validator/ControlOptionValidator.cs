using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace ShootOut.Option
{
    public sealed class ControlOptionValidator : IOptionValidator<ControlOption>
    {
        private const char BRACE_LEFT = '<';
        private const string BRACE_RIGHT = ">/";
        private const string SLASH = "/";
        private const string DOUBLE_SLASH = "//";
        private const string ASTERISK = "*";
        private const string GUID_FORMAT = "D";

        private readonly ControlBinding[] defaults;
        private readonly Dictionary<Guid, int> indices = new();

        public ControlOptionValidator()
        {
            defaults = OptionDefaults.DefaultControlOption().bindings;

            for (int i = 0; i < defaults.Length; i++)
            {
                Guid id = Guid.ParseExact(defaults[i].id, GUID_FORMAT);
                indices.Add(id, i);
            }
        }

        public bool IsValid(ControlOption option)
        {
            if (option?.bindings == null ||
                option.bindings.Length != defaults.Length)
            {
                return false;
            }

            for (int i = 0; i < defaults.Length; i++)
            {
                if (!isValidBinding(option.bindings[i], defaults[i]))
                {
                    return false;
                }
            }

            return true;
        }

        public ControlOption Repair(ControlOption option)
        {
            option ??= new ControlOption();

            if (IsValid(option))
            {
                return option;
            }

            ControlBinding[] repaired = Array.ConvertAll(
                defaults,
                binding => new ControlBinding(binding));

            if (option.bindings != null)
            {
                repairBinding(repaired);
            }

            option.bindings = repaired;
            return option;
        }

        internal bool TryResolve(
            ControlOption option,
            out Dictionary<Guid, string> overrides)
        {
            overrides = null;

            if (!IsValid(option))
            {
                return false;
            }

            Dictionary<Guid, string> result = new();

            foreach (ControlBinding binding in option.bindings)
            {
                if (!binding.isDefault)
                {
                    Guid id = Guid.ParseExact(binding.id, GUID_FORMAT);
                    result.Add(id, binding.path);
                }
            }

            overrides = result;
            return true;
        }
        
        private void repairBinding(ControlBinding[] bindings)
        {
            HashSet<Guid> processed = new();

            foreach (ControlBinding binding in bindings)
            {
                if (binding == null ||
                    !Guid.TryParseExact(binding.id, GUID_FORMAT, out Guid id) ||
                    !indices.TryGetValue(id, out int index))
                {
                    continue;
                }

                ControlBinding defaultBinding = defaults[index];

                if (binding.action != defaultBinding.action)
                {
                    continue;
                }

                if (!binding.isDefault && !isValidPath(binding.path))
                {
                    continue;
                }

                // 중복된 항목은 먼저 발견한 유효한 항목을 사용한다.
                if (!processed.Add(id))
                {
                    continue;
                }

                if (binding.isDefault ||
                    string.Equals(
                        binding.path,
                        defaultBinding.path,
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                bindings[index].path = binding.path;
                bindings[index].isDefault = false;
            }
        }

        private static bool isValidBinding(
            ControlBinding binding,
            ControlBinding defaultBinding)
        {
            if (binding == null ||
                binding.id != defaultBinding.id ||
                binding.action != defaultBinding.action)
            {
                return false;
            }

            if (binding.isDefault)
            {
                return binding.path == defaultBinding.path;
            }

            return isValidPath(binding.path) &&
                !string.Equals(
                    binding.path,
                    defaultBinding.path,
                    StringComparison.OrdinalIgnoreCase);
        }

        private static bool isValidPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path) ||
                path[0] != BRACE_LEFT ||
                path.IndexOf(BRACE_RIGHT, StringComparison.Ordinal) < 2 ||
                path.EndsWith(SLASH, StringComparison.Ordinal) ||
                path.Contains(ASTERISK) ||
                path.Contains(DOUBLE_SLASH) ||
                path.LastIndexOf(BRACE_LEFT) != 0)
            {
                return false;
            }

            return !string.IsNullOrEmpty(InputControlPath.TryGetControlLayout(path));
        }
    }
}
