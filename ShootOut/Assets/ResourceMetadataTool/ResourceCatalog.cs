using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;
using UnityEngine;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("ResourceMetadataTool.Editor")]

namespace ResourceMetadataTool
{
    [Serializable]
    public struct ResourceAssetReference : IEquatable<ResourceAssetReference>
    {
        public string guid;
        // 이 카탈로그에서 0은 파일의 메인 에셋, 나머지는 Unity의 실제 서브 에셋 ID입니다.
        public long localFileId;

        public bool Equals(ResourceAssetReference other)
        {
            return localFileId == other.localFileId && string.Equals(guid, other.guid, StringComparison.OrdinalIgnoreCase);
        }

        public override bool Equals(object obj)
        {
            return obj is ResourceAssetReference other && Equals(other);
        }

        public override int GetHashCode()
        {
            return unchecked(StringComparer.OrdinalIgnoreCase.GetHashCode(guid ?? "") * 397 ^ localFileId.GetHashCode());
        }
    }

    [Serializable]
    public struct Resource
    {
        public ResourceAssetReference resource;
        public string key;
        public ResourcePriorityMode priorityMode;
        public int priority;
        public string priorityFunction;
        public long memorySizeBytes;
        public ResourceMemoryCost loadMemory;
        public bool hasLoadMemory;
        public bool measuredInPlayMode;
        public string measuredAssetHash;
        public string memoryUnit;
        public string address;          // 파일 단위 Addressables 주소
        public string label;
        public string group;            // 지정한 Addressables 그룹 이름. 비어 있으면 기존 그룹을 사용합니다.
        public string loadKey;          // 마지막 저장에서 확인한 런타임 키. 서브 에셋은 주소[이름].
        public string assetPath;        // Unity 프로젝트 기준 경로
        public string assetName;        // 이 행에서 참조하는 Unity 오브젝트 이름
        public string assetType;        // 네임스페이스를 포함한 Unity 오브젝트 타입 이름
        public string fileExtension;    // 에셋 파일의 확장자(점 포함). 폴더는 비어 있습니다.
        public string original_address; // 기록된 원본의 OS 경로
        public string originalFileName;

        public string GetResourcesKey()
        {
            const string FOLDER = "/Resources/";
            if (resource.localFileId != 0 || string.IsNullOrEmpty(assetPath) ||
                assetPath.IndexOf("/Editor/", StringComparison.OrdinalIgnoreCase) >= 0) return null;
            int start = assetPath.LastIndexOf(FOLDER, StringComparison.OrdinalIgnoreCase);
            if (start < 0) return null;
            string relative = assetPath.Substring(start + FOLDER.Length);
            return relative.Substring(0, relative.Length - Path.GetExtension(relative).Length);
        }

        public string GetRuntimeKey()
        {
            return string.IsNullOrEmpty(loadKey) ? GetResourcesKey() : loadKey;
        }

        public void SetOriginalPath(string path)
        {
            original_address = path ?? "";
            int separator = Math.Max(original_address.LastIndexOf('/'), original_address.LastIndexOf('\\'));
            originalFileName = original_address.Substring(separator + 1);
        }

        public void ClearSize()
        {
            memorySizeBytes = 0;
            hasLoadMemory = false;
            loadMemory = default;
            measuredInPlayMode = false;
            measuredAssetHash = "";
        }
    }

    // 이 카탈로그가 변경한 주소와 새로 붙인 라벨만 추적합니다.
    [Serializable]
    public sealed class AddressableState
    {
        public string guid;
        public string lastAddress;
        public string restoreAddress;
        public List<string> addedLabels = new List<string>();
    }

    [Serializable]
    public sealed partial class ResourceCatalog : ISerializationCallbackReceiver
    {
        public const string DEFAULT_RESOURCES_KEY = "ResourceCatalog";
        [SerializeField] private int version;

        public int GetVersion()
        {
            return version;
        }

        public List<Resource> resources;
        public List<AddressableState> addressableState;
        public ResourceGroupTree groups;

        public static ResourceCatalog CreateEmpty()
        {
            return new ResourceCatalog
            {
                resources = new List<Resource>(),
                groups = new ResourceGroupTree(),
                addressableState = new List<AddressableState>()
            };
        }

        public static ResourceCatalog FromJson(string json)
        {
            return FromJson(json, null);
        }

        internal static ResourceCatalog FromJson(string json, Func<string, string> translate)
        {
            if (hasArray(json, nameof(groups))) return SceneResourceDocument.Read(json, translate);
            var loaded = new ResourceCatalog();
            JsonUtility.FromJsonOverwrite(json, loaded);
            // JsonUtility materializes an empty list for an omitted or null array.
            if (loaded.resources?.Count == 0 && !hasArray(json, nameof(resources))) loaded.resources = null;
            loaded.Validate(translate);
            return loaded;
        }

        private static bool hasArray(string json, string field)
        {
            using var reader = JsonReaderWriterFactory.CreateJsonReader(Encoding.UTF8.GetBytes(json), XmlDictionaryReaderQuotas.Max);
            reader.MoveToContent();
            reader.ReadStartElement();
            bool found = reader.IsStartElement(field) || reader.ReadToNextSibling(field);
            return found && reader.GetAttribute("type") == "array";
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
            resetVersion();
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            resetVersion();
        }

        private void resetVersion()
        {
            version = 0;
        }

        internal void Validate(Func<string, string> translate)
        {
            var assets = validateResources(translate);
            validateAddressableState(translate);
            if (groups == null || !groups.IsValid(assets))
                throw invalid(translate, "The scene group tree is invalid.", "씬 그룹 트리가 올바르지 않습니다.");
            if (GetIsSceneCatalog()) validateScene(translate);
            else groups.EnsureAssigned(resources);
        }

        private HashSet<ResourceAssetReference> validateResources(Func<string, string> translate)
        {
            if (resources == null)
                throw invalid(translate, "Choose a JSON file with a resources array.", "resources 배열이 있는 JSON 파일을 선택하세요.");

            var seen = new HashSet<ResourceAssetReference>();
            for (int i = 0; i < resources.Count; i++)
            {
                Resource row = resources[i];
                if (!tryGuid(row.resource.guid, out Guid guid))
                    throw invalid(translate, "Entry {0} has an invalid asset GUID.", "{0}번째 항목의 에셋 GUID가 올바르지 않습니다.", i + 1);
                row.resource.guid = guid.ToString("N");
                if (!seen.Add(row.resource))
                    throw invalid(translate, "The asset in entry {0} is already in the list.", "{0}번째 항목과 같은 에셋이 이미 목록에 있습니다.", i + 1);
                if (row.memorySizeBytes < 0 || row.loadMemory.cpuBytes < 0 || row.loadMemory.gpuBytes < 0 ||
                    (row.hasLoadMemory && row.loadMemory.cpuBytes == 0))
                    throw invalid(translate, "Entry {0} has an invalid memory size.", "{0}번째 항목의 메모리 크기가 올바르지 않습니다.", i + 1);
                if (!row.hasLoadMemory) row.ClearSize();
                if (!string.IsNullOrEmpty(row.original_address)) row.SetOriginalPath(row.original_address);
                row.memoryUnit = ResourceSize.DisplayUnit(row.memoryUnit);
                resources[i] = row;
            }
            return seen;
        }

        private void validateAddressableState(Func<string, string> translate)
        {
            addressableState ??= new List<AddressableState>();
            var tracked = new HashSet<Guid>();
            foreach (var state in addressableState)
            {
                if (state == null || !tryGuid(state.guid, out Guid id) || !tracked.Add(id))
                    throw invalid(translate, "The Addressables sync history is invalid.", "Addressables 동기화 이력이 올바르지 않습니다.");
                state.guid = id.ToString("N");
                state.addedLabels ??= new List<string>();
            }
        }

        private static bool tryGuid(string value, out Guid guid)
        {
            return Guid.TryParseExact(value, "N", out guid) && guid != Guid.Empty;
        }

        private static InvalidDataException invalid(Func<string, string> translate, string english, string fallback, int row = 0)
        {
            return new InvalidDataException(string.Format(translate?.Invoke(english) ?? fallback, row));
        }
    }
}
