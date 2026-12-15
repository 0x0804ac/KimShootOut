using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ShootOut.Option
{
    public sealed class ControlOptionValidator : IOptionValidator<ControlOption>
    {
        private const string NULL = "null";
        private const string BINDINGS = "bindings";
        private const string ID = "id";
        private const string ACTION = "action";
        private const string PATH = "path";
        private const string GUID_FORMAT = "D";

        private static readonly JsonLoadSettings sJsonLoadSettings = new()
        {
            DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Ignore
        };

        public bool IsValid(ControlOption option)
        {
            return TryGetOverrides(option, out _);
        }

        public ControlOption Repair(ControlOption option)
        {
            if (option == null)
            {
                return OptionDefaults.DefaultControlOption();
            }

            string json = option.bindingOverridesJson;
            if (json == string.Empty)
            {
                return option;
            }

            if (json == null ||
                !tryReadBindings(json, out JArray bindings) ||
                bindings.Count == 0)
            {
                option.bindingOverridesJson = string.Empty;
                return option;
            }

            JArray repairedBindings = new();
            HashSet<Guid> bindingIds = new(bindings.Count);

            foreach (JToken item in bindings)
            {
                if (!tryGetBinding(
                        item, out Guid id, out string action, out string path) ||
                    !bindingIds.Add(id))
                {
                    continue;
                }

                JObject binding = new()
                {
                    [ID] = id.ToString(GUID_FORMAT),
                    [ACTION] = action,
                    [PATH] = path
                };

                repairedBindings.Add(binding);
            }

            if (repairedBindings.Count == 0)
            {
                option.bindingOverridesJson = string.Empty;
                return option;
            }

            JObject root = new()
            {
                [BINDINGS] = repairedBindings
            };

            option.bindingOverridesJson = root.ToString(Formatting.None);
            return option;
        }

        internal bool TryGetOverrides(
            ControlOption option,
            out Dictionary<Guid, string> overrides)
        {
            overrides = null;

            if (option == null)
            {
                return false;
            }

            string json = option.bindingOverridesJson;
            if (json == null)
            {
                return false;
            }
            if (json == string.Empty)
            {
                overrides = new();
                return true;
            }

            if (!tryReadBindings(json, out JArray bindings))
            {
                return false;
            }

            Dictionary<Guid, string> result = new(bindings.Count);

            foreach (JToken item in bindings)
            {
                if (!tryGetBinding(item, out Guid id, out _, out string path) ||
                    !result.TryAdd(id, path))
                {
                    return false;
                }
            }

            overrides = result;
            return true;
        }

        private static bool tryReadBindings(string json, out JArray bindings)
        {
            bindings = null;

            try
            {
                JObject root = JObject.Parse(json, sJsonLoadSettings);
                bindings = root[BINDINGS] as JArray;
                return bindings != null;
            }
            catch (JsonReaderException)
            {
                return false;
            }
        }

        private static bool tryGetBinding(
            JToken item,
            out Guid bindingId,
            out string action,
            out string path)
        {
            bindingId = Guid.Empty;
            action = null;
            path = null;

            if (item is not JObject binding ||
                !tryGetString(binding, ID, out string id) ||
                !Guid.TryParseExact(id, GUID_FORMAT, out bindingId) ||
                bindingId == Guid.Empty)
            {
                return false;
            }

            if (!tryGetString(binding, ACTION, out action) ||
                !tryGetString(binding, PATH, out path))
            {
                return false;
            }

            return !string.IsNullOrWhiteSpace(path) && path != NULL; // 추후에 path 값에 대한 추가 검증을 진행할 수 있음
        }

        private static bool tryGetString(JObject obj, string name, out string value)
        {
            JToken token = obj[name];
            if (token == null || token.Type != JTokenType.String)
            {
                value = null;
                return false;
            }

            value = (string)token;
            return true;
        }
    }
}
