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
            if (tryRead(MAX_ATTEMPTS, out Option loaded) &&
                tryRepairLoadedOption(loaded, current, out option))
            {
                return true;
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
                writeAndReplace(option, tempPath);
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
            {
                Debug.LogWarning($"옵션 저장 실패 ({filePath}) {ex.Message}");
                return false;
            }
            finally
            {
                removeTempFile(tempPath);
            }
        }

        private bool tryRead(int readAttempts, out Option loaded)
        {
            loaded = null;

            if (readAttempts <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(readAttempts));
            }

            for (int attempt = 1; attempt <= readAttempts; attempt++)
            {
                try
                {
                    loaded = readOption(File.ReadAllText(filePath));
                    Debug.Log($"옵션 파일 {filePath}을 성공적으로 불러왔습니다.");
                    return true;
                }
                catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
                {
                    Debug.Log($"옵션 파일 {filePath}이 없습니다.");
                    return false;
                }
                catch (UnauthorizedAccessException ex)
                {
                    Debug.LogWarning($"옵션 파일 {filePath}을 읽을 권한이 없습니다: {ex.Message}");
                    return false;
                }
                catch (Exception ex) when (ex is IOException or JsonException)
                {
                    if (attempt == MAX_ATTEMPTS)
                    {
                        Debug.LogWarning($"옵션 파일 {filePath} 읽기 실패 ({attempt}회 시도됨): {ex.Message}");
                    }
                }
            }

            return false;
        }

        private bool tryRepairLoadedOption(Option loaded, Option current, out Option repaired)
        {
            if (current?.controlOption != null &&
                loaded.controlOption?.bindings == null)
            {
                loaded.controlOption = new ControlOption(current.controlOption);
            }

            repaired = validator.Repair(loaded);
            if (!validator.IsValid(repaired))
            {
                Debug.LogWarning("복구한 옵션을 현재 환경에서 사용할 수 없습니다.");
                return false;
            }

            return true;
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

        private void writeAndReplace(Option option, string tempPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(filePath));
            File.WriteAllText(tempPath, JsonUtility.ToJson(option));
            if (File.Exists(filePath))
            {
                File.Replace(tempPath, filePath, null);
                Debug.Log($"기존 옵션 파일 {filePath}에 저장했습니다.");
            }
            else
            {
                File.Move(tempPath, filePath);
                Debug.Log($"새 옵션 파일 {filePath}을 저장했습니다.");
            }
        }

        private static void removeTempFile(string tempPath)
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
                Debug.LogWarning($"옵션 임시 파일 {tempPath}을 제거하지 못했습니다: {ex.Message}");
            }
        }
    }
}
