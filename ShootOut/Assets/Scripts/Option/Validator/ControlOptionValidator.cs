using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ShootOut.Option
{
    public sealed class ControlOptionValidator : IOptionValidator<ControlOption>
    {
        public const string NULL = "null";

        public bool IsValid(ControlOption option)
        {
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
                return true; // 빈 json: 덮어쓸 값 없으므로 모두 기본값으로 실행
            }

            JObject root;
            try
            {
                root = JObject.Parse(json, new JsonLoadSettings
                {
                    // 항목 중복을 허용하지 않음
                    DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
                });
            }
            catch (JsonReaderException)
            {
                // 항목 중복을 포함한 오류 발생
                return false;
            }

            if (root["bindings"] is not JArray bindings)
            {
                // "bindings": [] 형식이 아닐 경우
                return false;
            }

            HashSet<Guid> bindingIds = new();

            foreach (JToken item in bindings)
            {
                if (item is not JObject binding)
                {
                    return false;
                }

                if (!tryGetString(binding, "id", out string id) ||
                    !Guid.TryParseExact(id, "D", out Guid bindingId) ||
                    bindingId == Guid.Empty ||
                    !bindingIds.Add(bindingId))
                {
                    return false;
                }

                if (!tryGetString(binding, "action", out _) ||
                    !tryGetString(binding, "path", out string path) ||
                    !tryGetString(binding, "interactions", out string interactions) ||
                    !tryGetString(binding, "processors", out string processors))
                {
                    return false;
                }

                // 설치된 Input System은 재지정하지 않은 속성을 문자열 "null"로 저장합니다.
                if (path == NULL && interactions == NULL && processors == NULL)
                {
                    return false; // 세 속성이 모두 "null"이면 유효하지 않음
                }
            }

            return true;
        }

        public ControlOption Repair(ControlOption option)
        {
            if (!IsValid(option))
            {
                if (option == null)
                {
                    return OptionDefaults.DefaultControlOption();
                }

                /* 여기에서 option 복구 */
            }

            return option;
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
