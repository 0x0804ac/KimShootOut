#if UNITY_EDITOR
using ShootOut.Core.Pool;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using static UnityEngine.GraphicsBuffer;
using PoolEntry = ShootOut.Core.Pool.PoolConfig.PoolEntry;

namespace ShootOut.Editor
{
    [CustomEditor(typeof(PoolConfig))]
    public class PoolEntryConfigEditor : UnityEditor.Editor
    {
        private const string outputPath = "Assets/Scripts/Core/Pool/PoolKey.cs";

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            EditorGUILayout.Space(10);

            if (GUILayout.Button("Register PoolKey", GUILayout.Height(30)))
            {
                GenerateEnum((PoolConfig)target);
            }
        }

        private void GenerateEnum(PoolConfig config)
        {
            StringBuilder sb = new StringBuilder();

            sb.AppendLine("//이 파일은 에디터 툴에 의해 자동 생성되었습니다. 직접 수정하지 마세요.");
            sb.AppendLine("//This file was created by PoolEntryConfigEditor tool. Please do not modify it.");
            sb.AppendLine("public enum PoolKey");
            sb.AppendLine("{");

            List<PoolEntry> entries = config.GetEntries();

            for (int i = 0; i < entries.Count; i++)
            {
                string cleanName = entries[i].key.Trim().Replace(" ", "_");
                if (string.IsNullOrEmpty(cleanName))
                {
                    continue;
                }
                sb.AppendLine($"    {cleanName} = {i}, ");
            }

            sb.AppendLine("}");

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            File.WriteAllText(outputPath, sb.ToString(), Encoding.UTF8);

            AssetDatabase.ImportAsset(outputPath, ImportAssetOptions.ForceUpdate);
        }
    }
}
#endif