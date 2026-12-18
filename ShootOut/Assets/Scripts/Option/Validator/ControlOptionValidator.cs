using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace ShootOut.Option
{
    public sealed class ControlOptionValidator : IOptionValidator<ControlOption>
    {
        private const string BINDINGS = "bindings";
        private const string ID = "id";
        private const string ACTION = "action";
        private const string PATH = "path";
        private const string GUID_FORMAT = "D";

        private static readonly JsonLoadSettings sSettings = new()
        {
            // 검증 및 복구 시 중복 속성의 데이터 처리 방식
            DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
        };

        private readonly Dictionary<Guid, string> actionNames = new();

        public ControlOptionValidator() : this(InputSystem.actions)
        {
            //
        }

        public ControlOptionValidator(InputActionAsset inputActions)
        {
            if (inputActions == null)
            {
                throw new ArgumentNullException(nameof(inputActions));
            }

            // 옵션 적용은 경로만 바꾸므로 고정된 액션 정의의 ID 목록은 한 번만 구성한다.
            foreach (InputActionMap map in inputActions.actionMaps)
            {
                foreach (InputBinding binding in map.bindings)
                {
                    if (!binding.isComposite)
                    {
                        actionNames.Add(binding.id, $"{map.name}/{binding.action}");
                    }
                }
            }
        }

        public bool IsValid(ControlOption option)
        {
            return TryResolve(option, out _);
        }

        public ControlOption Repair(ControlOption option)
        {
            if (option == null)
            {
                return OptionDefaults.DefaultControlOption();
            }

            if (string.IsNullOrEmpty(option.bindingOverridesJson) ||
                !tryReadBindings(option.bindingOverridesJson, out JArray bindings))
            {
                option.bindingOverridesJson = string.Empty;
                return option;
            }

            JArray repairedBindings = repairBindingsJArray(bindings);

            if (repairedBindings.Count == 0)
            {
                option.bindingOverridesJson = string.Empty;
            }
            else if (repairedBindings.Count != bindings.Count)
            {
                option.bindingOverridesJson = new JObject
                {
                    [BINDINGS] = repairedBindings
                }.ToString(Formatting.None);
            }

            return option;
        }

        internal bool TryResolve(ControlOption option, out Dictionary<Guid, string> overrides)
        {
            overrides = null;
            string json = option?.bindingOverridesJson;
            if (json == string.Empty)
            {
                overrides = new();
                return true;
            }

            if (json == null || !tryReadBindings(json, out JArray bindings))
            {
                return false;
            }

            Dictionary<Guid, string> result = new(bindings.Count);
            foreach (JToken item in bindings)
            {
                if (!tryReadBinding(item, out Guid id, out string path) || !result.TryAdd(id, path))
                {
                    return false;
                }
            }

            overrides = result;
            return true;
        }

        private static bool tryReadBindings(string json, out JArray bindings)
        {
            try
            {
                bindings = JObject.Parse(json, sSettings)[BINDINGS] as JArray;
                return bindings != null;
            }
            catch (JsonException)
            {
                bindings = null;
                return false;
            }
        }

        private bool tryReadBinding(JToken item, out Guid id, out string path)
        {
            id = Guid.Empty;
            path = null;
            if (item is not JObject binding ||
                binding[ID]?.Type != JTokenType.String ||
                !Guid.TryParseExact((string)binding[ID], GUID_FORMAT, out id) ||
                !actionNames.TryGetValue(id, out string expectedAction) ||
                binding[ACTION]?.Type != JTokenType.String ||
                !string.Equals(expectedAction, (string)binding[ACTION], StringComparison.OrdinalIgnoreCase) ||
                binding[PATH]?.Type != JTokenType.String)
            {
                return false;
            }

            path = (string)binding[PATH];
            if (string.IsNullOrWhiteSpace(path) ||
                path[0] != '<' ||
                path.IndexOf(">/", StringComparison.Ordinal) < 2 ||
                path.EndsWith("/", StringComparison.Ordinal) ||
                path.Contains("*") ||
                path.Contains("//") ||
                path.LastIndexOf('<') != 0)
            {
                return false;
            }

            return !string.IsNullOrEmpty(InputControlPath.TryGetControlLayout(path));
        }

        private JArray repairBindingsJArray(JArray bindings)
        {
            HashSet<Guid> idSet = new(); // 중복 검사를 위해 사용되는 집합
            JArray preserved = new();
            foreach (JToken item in bindings)
            {
                if (tryReadBinding(item, out Guid id, out _) && idSet.Add(id))
                {
                    preserved.Add(item);
                }
            }

            return preserved;
        }
    }
}
