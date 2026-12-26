using System;
using System.Collections.Generic;
using System.IO;
using ShootOut.Core.Resources;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using static UnityEditor.L10n;

namespace ShootOut.Editor.ResourceMetadataTool
{
    // 편집 중에는 Unity 오브젝트를 참조하고, 저장할 때만 최신 경로와 로드 키를 구합니다.
    [Serializable]
    internal sealed class ResourceCatalogFile
    {
        [Serializable]
        internal sealed class Group
        {
            public string name;
            public List<Item> resources = new();
        }

        [Serializable]
        internal sealed class Item
        {
            public string key = "";
            public Object asset;
        }

        [SerializeField] private List<Group> groups = new();

        internal List<Group> GetGroups()
        {
            return groups;
        }

        internal static ResourceCatalogFile Read(TextAsset file)
        {
            var catalog = new ResourceCatalogFile();
            foreach (var data in ResourceConfig.Read(file).GetGroups())
            {
                if (data.resources == null)
                {
                    throw new InvalidDataException(data.name + " — " + Tr("Missing resources array."));
                }

                var group = new Group { name = data.name };
                foreach (var entry in data.resources)
                {
                    group.resources.Add(new Item { key = entry.key, asset = ResourceFiles.GetAsset(entry) });
                }
                catalog.groups.Add(group);
            }
            return catalog;
        }

        private ResourceConfig buildConfig()
        {
            var data = new ResourceConfig.Group[groups.Count];
            var names = new HashSet<string>();
            for (int i = 0; i < groups.Count; i++)
            {
                Group group = groups[i];
                string name = group.name?.Trim();
                if (string.IsNullOrEmpty(name) || !names.Add(name))
                {
                    throw new InvalidDataException(Tr("Enter a unique group name.") + " " + name);
                }

                data[i] = new ResourceConfig.Group { name = name, resources = buildEntries(group) };
            }
            return new ResourceConfig(data);
        }

        private static ResourceConfig.Entry[] buildEntries(Group group)
        {
            var entries = new ResourceConfig.Entry[group.resources.Count];
            var keys = new HashSet<string>();
            for (int i = 0; i < group.resources.Count; i++)
            {
                Item item = group.resources[i];
                string key = item.key?.Trim();
                if (string.IsNullOrEmpty(key) || !keys.Add(key))
                {
                    string message = Tr("Enter a unique key within this group.");
                    throw new InvalidDataException(group.name + " — " + message + " " + key);
                }
                entries[i] = ResourceFiles.GetEntry(key, item.asset);
            }
            return entries;
        }

        internal TextAsset Save(string path)
        {
            if (!ResourceMetadataImporter.IsMetadata(path))
            {
                throw new InvalidDataException(Tr("Select a .resmeta or .resmetad file."));
            }

            string json = JsonUtility.ToJson(buildConfig(), true);
            // 검증과 쓰기가 모두 성공한 뒤 교체해 기존 파일과 .meta GUID를 보존합니다.
            string temporary = path + "." + Guid.NewGuid().ToString("N") + "~";
            try
            {
                File.WriteAllText(temporary, json);
                if (File.Exists(path))
                {
                    File.Replace(temporary, path, null);
                }
                else
                {
                    File.Move(temporary, path);
                }
            }
            finally
            {
                File.Delete(temporary);
            }

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<TextAsset>(path);
        }
    }
}
