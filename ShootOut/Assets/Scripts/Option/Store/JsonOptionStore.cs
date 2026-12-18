using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.IO;
using UnityEngine;

namespace ShootOut.Option
{
    public sealed class JsonOptionStore : IOptionStore
    {
        public const string OPTION_FILE_NAME = "options.json";
        public const string TEMP_FILE_EXTENSION = ".tmp";
        private const int MAX_ATTEMPTS = 5;

        private static readonly JsonSerializer sSerializer = new()
        {
            MetadataPropertyHandling = MetadataPropertyHandling.Ignore,
            ObjectCreationHandling = ObjectCreationHandling.Reuse
        };

        private readonly OptionValidator validator;
        private readonly string filePath;

        public JsonOptionStore(OptionValidator validator)
            : this(validator, Path.Combine(Application.persistentDataPath, OPTION_FILE_NAME))
        {
            //
        }

        public JsonOptionStore(OptionValidator validator, string filePath)
        {
            this.validator = validator
                ?? throw new ArgumentNullException(nameof(validator));
            this.filePath = Path.GetFullPath(filePath);
        }

        public bool TryLoad(out Option option, Option current = null)
        {
            for (int attempt = 1; attempt <= MAX_ATTEMPTS; attempt++)
            {
                try
                {
                    string json = File.ReadAllText(filePath);
                    Option loaded = readOption(json);

                    // 읽을 수 없는 값으로 현재 조작을 초기화하지 않는다.
                    if (current?.controlOption != null &&
                        !validator.IsValidControlOption(loaded.controlOption))
                    {
                        loaded.controlOption = new ControlOption(current.controlOption);
                    }

                    option = validator.Repair(loaded);
                    if (validator.IsValid(option))
                    {
                        return true;
                    }

                    Debug.LogWarning("복구한 옵션을 현재 환경에서 사용할 수 없습니다.");
                    break;
                }
                catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
                {
                    // 최초 실행 시에는 파일이 없다.
                    break;
                }
                catch (Exception ex) when (ex is IOException or JsonException)
                {
                    if (attempt == MAX_ATTEMPTS)
                    {
                        Debug.LogWarning($"옵션 읽기 {attempt}회 실패 ({filePath}) {ex.Message}");
                    }
                }
                catch (UnauthorizedAccessException ex)
                {
                    Debug.LogWarning($"옵션 읽기 권한 부족 ({filePath}) {ex.Message}");
                    break;
                }
            }

            option = validator.IsValid(current) ? current.Copy() : OptionDefaults.DefaultOption();
            return false;
        }

        public bool TrySave(Option option)
        {
            if (!validator.IsValid(option))
            {
                return false;
            }

            string tempPath = filePath + "." + Guid.NewGuid().ToString("N") + TEMP_FILE_EXTENSION;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(filePath));
                File.WriteAllText(tempPath, JsonUtility.ToJson(option));
                if (File.Exists(filePath))
                {
                    File.Replace(tempPath, filePath, null);
                }
                else
                {
                    File.Move(tempPath, filePath);
                }

                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
            {
                Debug.LogWarning($"옵션 저장 실패 ({filePath}) {ex.Message}");
                return false;
            }
            finally
            {
                try
                {
                    if (File.Exists(tempPath))
                    {
                        File.Delete(tempPath);
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    Debug.LogWarning($"옵션 임시 파일 정리 실패 ({tempPath}) {ex.Message}");
                }
            }
        }

        private static Option readOption(string json)
        {
            JObject root = JObject.Parse(json);
            if (root[nameof(Option.languageOption)] is not JObject &&
                root[nameof(Option.videoOption)] is not JObject &&
                root[nameof(Option.audioOption)] is not JObject &&
                root[nameof(Option.controlOption)] is not JObject)
            {
                throw new JsonSerializationException("인식 가능한 옵션 항목이 없습니다.");
            }

            // 누락된 항목이 유효하지 않은 값으로 남는다.
            Option loaded = OptionDefaults.InvalidOption();
            using JsonReader reader = root.CreateReader();

            sSerializer.Populate(reader, loaded);
            return loaded;
        }
    }
}
