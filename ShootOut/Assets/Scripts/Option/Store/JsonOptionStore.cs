using System;
using System.IO;
using UnityEngine;

namespace ShootOut.Option
{
    public sealed class JsonOptionStore : IOptionStore
    {
        public const string OPTION_FILE_NAME = "options.json";
        public const string TEMP_FILE_EXTENSION = ".tmp";

        private readonly OptionValidator validator;
        private readonly string filePath;

        private bool isSaving;
        private bool isLoading;

        public JsonOptionStore(OptionValidator validator)
        {
            this.validator = validator ??
                throw new ArgumentNullException(nameof(validator));
            filePath = Path.Combine(Application.persistentDataPath, OPTION_FILE_NAME);
        }

        public bool TryLoad(out Option option)
        {
            option = null;

            try
            {
                string json = File.ReadAllText(filePath);

                // 누락된 항목을 IsValid()을 통해 검출할 수 있도록 초기화
                Option loaded = OptionDefaults.InvalidOption();

                JsonUtility.FromJsonOverwrite(json, loaded);

                // 누락된 항목은 기본값으로 대체
                validator.RepairOption(loaded);

                option = loaded;
                return true;
            }
            catch (FileNotFoundException)
            {
                // 최초 실행 시 파일이 없음
                option = OptionDefaults.DefaultOption();
                return true;
            }
            catch (DirectoryNotFoundException)
            {
                option = OptionDefaults.DefaultOption();
                return true;
            }
            catch (Exception ex) when (ex is IOException
            or UnauthorizedAccessException
            or ArgumentException)
            {
                // 재시도 하도록 수정
                Debug.LogWarning($"옵션 파일 {filePath} 불러오기에 실패했습니다: {ex.Message}");
                return false;
            }
        }

        public bool TrySave(Option option)
        {
            if (!validator.IsValidOption(option))
            {
                return false;
            }

            string directory = Application.persistentDataPath;
            string tempPath = filePath + TEMP_FILE_EXTENSION;

            try
            {
                // 파일 생성 전에 부모 폴더가 없으면 DirectoryNotFoundException 발생
                Directory.CreateDirectory(directory);

                string json = JsonUtility.ToJson(option);
                File.WriteAllText(tempPath, json);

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
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning($"옵션 파일 {filePath} 저장에 실패했습니다: {ex.Message}");
                return false;
            }
        }
    }
}
