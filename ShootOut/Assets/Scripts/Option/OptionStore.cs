using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace ShootOut.Option
{
    public enum ELoadResult
    {
        Loaded,
        Missing,
        InvalidJson,
        UnsupportedVersion
    }

    // 저장이 끝나기 전까지 기존 파일을 유지해 재시도와 예기치 않은 종료를 처리한다.
    public sealed class OptionStore
    {
        private readonly string filePath;
        private readonly string legacyPath;

        public OptionStore(string filePath)
        {
            this.filePath = filePath;
            if (Path.GetFileName(filePath) == "option.json")
            {
                legacyPath = Path.Combine(Path.GetDirectoryName(filePath), "preferences.json");
            }
        }

        [Serializable]
        private sealed class FileHeader
        {
            public int schemaVersion = OptionData.SCHEMA_VERSION;
        }

        public ELoadResult TryLoad(OptionData defaults, out OptionData data)
        {
            data = defaults.Copy();
            string source = File.Exists(filePath) ? filePath : legacyPath;
            if (!File.Exists(source))
            {
                return ELoadResult.Missing;
            }

            string json = File.ReadAllText(source);
            ELoadResult result = readVersion(json, out _);
            if (result != ELoadResult.Loaded)
            {
                return result;
            }

            try
            {
                JsonUtility.FromJsonOverwrite(json, data);
                return ELoadResult.Loaded;
            }
            catch (ArgumentException)
            {
                data = defaults.Copy();
                return ELoadResult.InvalidJson;
            }
        }

        public void Save(OptionData data)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(filePath));
            string temporary = $"{filePath}.{Guid.NewGuid():N}.tmp";
            try
            {
                File.WriteAllText(temporary, JsonUtility.ToJson(data, true), new UTF8Encoding(false));
                // 첫 적용 때 원본을 새 이름으로 옮겨 기존 버전 검사와 백업 절차를 그대로 거친다.
                if (!File.Exists(filePath) && File.Exists(legacyPath))
                {
                    File.Move(legacyPath, filePath);
                }

                if (File.Exists(filePath))
                {
                    // 시작 후 파일이 바뀌었을 수도 있으므로 교체 시점의 버전을 확인한다.
                    ELoadResult result = readVersion(File.ReadAllText(filePath), out int version);
                    string backup = result == ELoadResult.UnsupportedVersion
                        ? $"{filePath}.v{version}.{Guid.NewGuid():N}.bak"
                        : null;
                    File.Replace(temporary, filePath, backup);
                }
                else
                {
                    File.Move(temporary, filePath);
                }
            }
            finally
            {
                File.Delete(temporary);
            }
        }

        private static ELoadResult readVersion(string json, out int version)
        {
            FileHeader header = new FileHeader();
            version = header.schemaVersion;
            if (string.IsNullOrWhiteSpace(json))
            {
                return ELoadResult.InvalidJson;
            }

            try
            {
                JsonUtility.FromJsonOverwrite(json, header);
            }
            catch (ArgumentException)
            {
                return ELoadResult.InvalidJson;
            }

            version = header.schemaVersion;
            return version == OptionData.SCHEMA_VERSION ? ELoadResult.Loaded : ELoadResult.UnsupportedVersion;
        }
    }
}
