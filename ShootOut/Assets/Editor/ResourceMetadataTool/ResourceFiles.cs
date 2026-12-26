using System.IO;
using ShootOut.Core.Resources;
using UnityEditor;
using UnityEditor.AddressableAssets;
using Object = UnityEngine.Object;
using static UnityEditor.L10n;

namespace ShootOut.Editor.ResourceMetadataTool
{
    internal static class ResourceFiles
    {
        internal static Object GetAsset(ResourceConfig.Entry entry)
        {
            string path = string.IsNullOrEmpty(entry.resource.guid)
                ? entry.assetPath
                : AssetDatabase.GUIDToAssetPath(entry.resource.guid);

            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            if (entry.resource.localFileId == 0)
            {
                return AssetDatabase.LoadMainAssetAtPath(path);
            }

            foreach (Object asset in AssetDatabase.LoadAllAssetRepresentationsAtPath(path))
            {
                if (asset != null && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string _, out long id)
                    && id == entry.resource.localFileId)
                {
                    return asset;
                }
            }
            return null;
        }

        internal static ResourceConfig.Entry GetEntry(string key, Object asset)
        {
            if (asset == null || asset is DefaultAsset || asset is SceneAsset || asset is MonoScript ||
                !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string guid, out long id))
            {
                throw new InvalidDataException(key + " — " + Tr("Select a saved asset in the Project window."));
            }

            string path = AssetDatabase.GetAssetPath(asset);
            bool main = AssetDatabase.IsMainAsset(asset);
            var entry = new ResourceConfig.Entry
            {
                key = key,
                resource = new ResourceConfig.AssetId { guid = guid, localFileId = main ? 0 : id },
                assetName = asset.name,
                assetPath = path,
                loadKey = ""
            };

            // 주소는 Addressables 설정에서만 관리합니다. 폴더 단위로 등록한 에셋도 포함합니다.
            var settings = AddressableAssetSettingsDefaultObject.GetSettings(false);
            var addressable = settings?.FindAssetEntry(guid, true);
            if (addressable == null)
            {
                // 런타임과 같은 기준으로 Resources 경로를 검증합니다.
                entry.GetResourcesPath();
                return entry;
            }

            string address = addressable.address;
            if (string.IsNullOrWhiteSpace(address) || address.Contains('[') || address.Contains(']'))
            {
                throw new InvalidDataException(key + " — " + Tr("Invalid Addressables address."));
            }

            if (!main && !hasUniqueName(path, asset))
            {
                throw new InvalidDataException(key + " — " + Tr("A unique sub-asset name could not be determined."));
            }
            entry.loadKey = main ? address : address + "[" + asset.name + "]";
            return entry;
        }

        private static bool hasUniqueName(string path, Object asset)
        {
            if (string.IsNullOrEmpty(asset.name) || asset.name.Contains('[') || asset.name.Contains(']'))
            {
                return false;
            }

            bool found = false;
            foreach (Object candidate in AssetDatabase.LoadAllAssetRepresentationsAtPath(path))
            {
                if (candidate != null && candidate.name == asset.name)
                {
                    if (candidate != asset)
                    {
                        return false;
                    }
                    found = true;
                }
            }
            return found;
        }
    }
}
