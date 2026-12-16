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
            return TryResolve(option, out _);
        }

        public ControlOption Repair(ControlOption option)
        {
            if (option == null)
            {
                return OptionDefaults.DefaultControlOption();
            }

            option.bindingOverridesJson =
                repairBindingOverridesJson(option.bindingOverridesJson);

            return option;
        }

        internal bool TryResolve(
            ControlOption option,
            out Dictionary<Guid, string> overrides)
        {
            return tryResolveBindingOverridesJson(
                option?.bindingOverridesJson, out overrides);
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

        private static bool tryReadBinding(
            JToken item,
            out Guid bindingId,
            out string action,
            out string path)
        {
            bindingId = Guid.Empty;
            action = null;
            path = null;

            if (item is not JObject binding ||
                !tryReadString(binding, ID, out string id) ||
                !Guid.TryParseExact(id, GUID_FORMAT, out bindingId) ||
                bindingId == Guid.Empty)
            {
                return false;
            }

            if (!tryReadString(binding, ACTION, out action) ||
                !tryReadString(binding, PATH, out path))
            {
                return false;
            }

            return !string.IsNullOrWhiteSpace(path) && path != NULL; // 추후에 path 값에 대한 추가 검증을 진행할 수 있음
        }

        private static bool tryReadString(JObject obj, string name, out string value)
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

        private static bool tryResolveBindingOverridesJson(
            string json,
            out Dictionary<Guid, string> overrides)
        {
            overrides = null;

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
                if (!tryReadBinding(item, out Guid id, out _, out string path) ||
                    !result.TryAdd(id, path))
                {
                    return false;
                }
            }

            overrides = result;
            return true;
        }

        private static string repairBindingOverridesJson(string json)
        {
            if (json == string.Empty)
            {
                return json;
            }

            if (json == null ||
                !tryReadBindings(json, out JArray bindings) ||
                bindings.Count == 0)
            {
                return string.Empty;
            }

            JArray repairedBindings = new();
            HashSet<Guid> bindingIds = new(bindings.Count);

            foreach (JToken item in bindings)
            {
                if (!tryReadBinding(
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
                return string.Empty;
            }

            JObject root = new()
            {
                [BINDINGS] = repairedBindings
            };

            return root.ToString(Formatting.None);
        }
    }
}
