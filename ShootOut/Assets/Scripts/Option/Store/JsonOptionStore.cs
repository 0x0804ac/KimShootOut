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
                replaceInvalidWithDefault(loaded);

                option = loaded;
                return true;
            }
            catch (FileNotFoundException)
            {
                // 최초 실행 시 파일이 없음
                return false;
            }
            catch (DirectoryNotFoundException)
            {
                return false;
            }
            catch (Exception ex) when (ex is IOException
            or UnauthorizedAccessException
            or ArgumentException)
            {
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

                string json = JsonUtility.ToJson(option, true);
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

        private void replaceInvalidWithDefault(Option option)
        {
            replaceLanguageOptionWithDefault(option.languageOption);
            replaceVideoOptionWithDefault(option.videoOption);
            replaceAudioOptionWithDefault(option.audioOption);
            replaceControlOptionWithDefault(option.controlOption);
        }

        private void replaceLanguageOptionWithDefault(LanguageOption option)
        {
            LanguageOptionValidator languageOptionValidator = validator.GetLanguageOptionValidator();
            if (!languageOptionValidator.IsValid(option))
            {
                // replace invalid value with default
            }
        }

        private void replaceVideoOptionWithDefault(VideoOption option)
        {
            VideoOptionValidator videoOptionValidator = validator.GetVideoOptionValidator();
            if (!videoOptionValidator.IsValid(option))
            {
                // replace invalid value with default
            }
        }

        private void replaceAudioOptionWithDefault(AudioOption option)
        {
            AudioOptionValidator audioOptionValidator = validator.GetAudioOptionValidator();
            if (!audioOptionValidator.IsValidVolume(option.musicVolumePercent))
            {
                option.musicVolumePercent = AudioOption.MAX_VOLUME_PERCENT;
            }
            if (!audioOptionValidator.IsValidVolume(option.sfxVolumePercent))
            {
                option.sfxVolumePercent = AudioOption.MAX_VOLUME_PERCENT;
            }
        }

        private void replaceControlOptionWithDefault(ControlOption option)
        {
            ControlOptionValidator controlOptionValidator = validator.GetControlOptionValidator();
            if (!controlOptionValidator.IsValid(option))
            {
                // replace invalid value with default
            }
        }
    }
}
