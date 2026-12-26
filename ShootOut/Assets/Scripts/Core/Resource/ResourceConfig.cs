using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ShootOut.Core.Resources
{
    // 편집기와 ResourceManager가 함께 사용하는 .resmeta 파일 형식입니다.
    [Serializable]
    public sealed class ResourceConfig
    {
        [Serializable]
        public struct Group
        {
            public string name;
            public Entry[] resources;
        }

        [Serializable]
        public struct AssetId
        {
            public string guid;
            // 메인 에셋은 0, 서브 에셋은 Unity가 부여한 파일 내부 ID입니다.
            public long localFileId;
        }

        [Serializable]
        public struct Entry
        {
            public string key;
            public string loadKey;
            public AssetId resource;
            public string assetName;
            public string assetPath;

            internal string GetGuidKey()
            {
                if (resource.localFileId != 0)
                {
                    return resource.guid + "[" + assetName + "]";
                }
                return resource.guid;
            }

            public string GetResourcesPath()
            {
                const string folder = "/Resources/";
                int start = assetPath?.LastIndexOf(folder, StringComparison.OrdinalIgnoreCase) ?? -1;
                if (start < 0 || resource.localFileId != 0 || assetPath.IndexOf("/Editor/", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    throw new InvalidDataException($"'{key}' needs an Addressables entry or a main asset in a Resources folder.");
                }
                return Path.ChangeExtension(assetPath.Substring(start + folder.Length), null);
            }
        }

        [SerializeField] private Group[] groups;
        [NonSerialized] private Dictionary<string, Entry[]> index;

        public ResourceConfig(Group[] groups)
        {
            this.groups = groups;
        }

        public Group[] GetGroups()
        {
            return groups;
        }

        public static ResourceConfig Read(TextAsset config)
        {
            var data = JsonUtility.FromJson<ResourceConfig>(config.text);
            if (data?.groups == null)
            {
                throw new InvalidDataException($"Invalid resource config '{config.name}'.");
            }
            return data;
        }

        internal Entry[] GetEntries(string groupName)
        {
            if (index == null)
            {
                var lookup = new Dictionary<string, Entry[]>(groups.Length);
                foreach (Group group in groups)
                {
                    if (string.IsNullOrEmpty(group.name) || group.resources == null || !lookup.TryAdd(group.name, group.resources))
                    {
                        throw new InvalidDataException($"Invalid or duplicate resource group '{group.name}'.");
                    }
                }
                index = lookup;
            }
            if (index.TryGetValue(groupName, out var entries))
            {
                return entries;
            }
            throw new KeyNotFoundException($"Group '{groupName}' not found.");
        }
    }
}
