using System.IO;
using UnityEngine;

namespace ShootOut.Option
{
    public sealed class JsonOptionStorage : IOptionStorage
    {
        private readonly string filePath;

        public JsonOptionStorage(string fileName = "option.json")
        {
            filePath = Path.Combine(
                Application.persistentDataPath,
                fileName);
        }

        public void Save(OptionData data)
        {
            string json = JsonUtility.ToJson(data, true);
            string tempPath = filePath + ".tmp";

            File.WriteAllText(tempPath, json);

            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }

            File.Move(tempPath, filePath);
        }

        public OptionData Load()
        {
            if (!Exists())
            {
                return null;
            }

            string json = File.ReadAllText(filePath);
            return JsonUtility.FromJson<OptionData>(json);
        }

        public bool Exists()
        {
            return File.Exists(filePath);
        }

        // 파일이 손상된 경우, 일부 설정이 누락된 경우, 다른 버전의 파일을 읽는 경우에 대한 처리 필요
    }
}
