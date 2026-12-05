using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace ResourceMetadataTool
{
    public enum ResourcePriorityMode { STATIC, DYNAMIC }

    public sealed partial class ResourceCatalog
    {
        public const string EXTENSION = "resmeta";
        internal const string ALTERNATE_EXTENSION = "resmetad";
        public string scene;
        public List<string> relatedScenes = new();

        public bool GetIsSceneCatalog()
        {
            return !string.IsNullOrWhiteSpace(scene);
        }

        public static bool IsMetadataPath(string path)
        {
            string extension = Path.GetExtension(path);
            return string.Equals(extension, "." + EXTENSION, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(extension, "." + ALTERNATE_EXTENSION, StringComparison.OrdinalIgnoreCase);
        }

        public static ResourceCatalog CreateScene(string address)
        {
            var catalog = CreateEmpty();
            catalog.scene = SceneAddress(address);
            return catalog;
        }

        public static string SceneAddress(string value)
        {
            string address = value?.Trim().Replace('\\', '/');
            if (string.IsNullOrEmpty(address) || address.Any(char.IsControl))
                throw new ArgumentException("Enter a scene address.");
            return address;
        }

        public void SetRelatedScenes(IEnumerable<string> addresses)
        {
            relatedScenes = (from value in addresses
                             where !string.IsNullOrWhiteSpace(value)
                             select SceneAddress(value)).Distinct(StringComparer.Ordinal).ToList();
        }

        public ResourceGroupNode AddGroup(string name, int priority = 0)
        {
            var group = new ResourceGroupNode { name = groupName(name), priority = priority, parentIndex = -1,
                endExclusive = groups.nodes.Count + 1 };
            groups.nodes.Add(group);
            return group;
        }

        public void RenameGroup(ResourceGroupNode group, string name)
        {
            group.name = groupName(name, group);
        }

        private string groupName(string value, ResourceGroupNode current = null)
        {
            string name = value?.Trim();
            if (string.IsNullOrEmpty(name) || name == "." || name == ".." || name.Any(char.IsControl) ||
                name.Contains("/") || name.Contains("\\"))
                throw new ArgumentException("Enter a group name without path separators.");
            if (groups.nodes.Any(hasSameName))
                throw new ArgumentException("A group with this name already exists.");
            return name;

            bool hasSameName(ResourceGroupNode group)
            {
                return group != current && group.name == name;
            }
        }

        public void RemoveGroup(ResourceGroupNode group)
        {
            if (!groups.nodes.Remove(group)) return;
            var removed = new HashSet<ResourceAssetReference>(group.members);
            resources.RemoveAll(wasRemoved);
            for (int i = 0; i < groups.nodes.Count; i++) groups.nodes[i].endExclusive = i + 1;

            bool wasRemoved(Resource row)
            {
                return removed.Contains(row.resource);
            }
        }

        public ResourceGroupNode OwnerOf(ResourceAssetReference asset)
        {
            return groups.nodes.Find(containsAsset);

            bool containsAsset(ResourceGroupNode group)
            {
                return group.members.Contains(asset);
            }
        }

        public void AssignToGroup(ResourceAssetReference asset, ResourceGroupNode target)
        {
            if (!groups.nodes.Contains(target)) throw new ArgumentException(nameof(target));
            var previous = OwnerOf(asset);
            if (previous == target) return;
            previous?.members.Remove(asset);
            target.members.Add(asset);
        }

        public void RemoveAsset(int index)
        {
            OwnerOf(resources[index].resource)?.members.Remove(resources[index].resource);
            resources.RemoveAt(index);
        }

        public void SetKey(int index, string value)
        {
            string key = value?.Trim();
            if (string.IsNullOrEmpty(key))
                throw new ArgumentException("Enter a unique resource key for this scene.");
            for (int i = 0; i < resources.Count; i++)
            {
                if (i != index && resources[i].key == key)
                    throw new ArgumentException("Enter a unique resource key for this scene.");
            }
            Resource row = resources[index];
            row.key = key;
            resources[index] = row;
        }

        public string ToJson(bool pretty = false)
        {
            return ToJson(pretty, null);
        }

        internal string ToJson(bool pretty, Func<string, string> translate)
        {
            Validate(translate);
            return GetIsSceneCatalog() ? JsonUtility.ToJson(SceneResourceDocument.From(this), pretty) : JsonUtility.ToJson(this, pretty);
        }

        private void validateScene(Func<string, string> translate)
        {
            scene = SceneAddress(scene);
            SetRelatedScenes(relatedScenes ?? new List<string>());
            var keys = new HashSet<string>(StringComparer.Ordinal);
            var members = new HashSet<ResourceAssetReference>();
            foreach (var group in groups.nodes)
                if (group.parentIndex != -1 || group.members.Any(isDuplicate))
                    throw invalid(translate, "Each resource must belong to exactly one scene group.", "각 리소스는 하나의 씬 그룹에 속해야 합니다.");
            if (members.Count != resources.Count)
                throw invalid(translate, "Each resource must belong to exactly one scene group.", "각 리소스는 하나의 씬 그룹에 속해야 합니다.");
            foreach (var row in resources)
            {
                if (string.IsNullOrWhiteSpace(row.key) || row.key != row.key.Trim() || !keys.Add(row.key))
                    throw invalid(translate, "Enter a unique resource key for this scene.", "씬에서 고유한 리소스 키를 입력하세요.");
                if (!Enum.IsDefined(typeof(ResourcePriorityMode), row.priorityMode) ||
                    row.priorityMode == ResourcePriorityMode.DYNAMIC && string.IsNullOrWhiteSpace(row.priorityFunction))
                    throw invalid(translate, "Enter the registered priority function name.", "등록할 우선순위 함수 이름을 입력하세요.");
            }

            bool isDuplicate(ResourceAssetReference id)
            {
                return !members.Add(id);
            }
        }
    }

    // The on-disk document owns its rows by group. The editor indexes the same rows for asset and memory operations.
    [Serializable]
    internal sealed class SceneResourceDocument
    {
        [Serializable]
        private sealed class Group
        {
            public string name;
            public int priority;
            public List<Resource> resources;
        }

        public int version;
        [SerializeField] private string scene;
        [SerializeField] private List<string> relatedScenes;
        [SerializeField] private List<Group> groups;
        [SerializeField] private List<AddressableState> addressableState;

        internal static SceneResourceDocument From(ResourceCatalog catalog)
        {
            var rows = catalog.resources.ToDictionary(getReference);
            return new SceneResourceDocument {
                version = catalog.GetVersion(), scene = catalog.scene, relatedScenes = catalog.relatedScenes,
                addressableState = catalog.addressableState,
                groups = (from node in catalog.groups.nodes
                          select new Group {
                              name = node.name,
                              priority = node.priority,
                              resources = (from id in node.members select rows[id]).ToList()
                          }).ToList()
            };
        }

        private static ResourceAssetReference getReference(Resource row)
        {
            return row.resource;
        }

        internal static ResourceCatalog Read(string json, Func<string, string> translate)
        {
            var data = JsonUtility.FromJson<SceneResourceDocument>(json);
            try { return data.toCatalog(translate); }
            catch (ArgumentException ex) { throw new InvalidDataException(translate?.Invoke(ex.Message) ?? ex.Message, ex); }
        }

        private ResourceCatalog toCatalog(Func<string, string> translate)
        {
            var catalog = ResourceCatalog.CreateScene(scene);
            catalog.relatedScenes = relatedScenes;
            catalog.addressableState = addressableState;
            foreach (var group in groups)
            {
                if (group?.resources == null) throw new InvalidDataException("Invalid scene group.");
                var node = catalog.AddGroup(group.name, group.priority);
                catalog.resources.AddRange(group.resources);
                foreach (var row in group.resources)
                    node.members.Add(row.resource);
            }
            catalog.Validate(translate);
            return catalog;
        }
    }
}
