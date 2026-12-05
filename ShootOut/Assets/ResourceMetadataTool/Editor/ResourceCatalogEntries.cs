using System;
using System.Collections.Generic;
using UnityEditor;
using Object = UnityEngine.Object;

namespace ResourceMetadataTool.Editor
{
    internal enum RegistrationChange { NONE, SOURCE_RECORDED, ASSET_REGISTERED }

    internal sealed class ResourceCatalogEntries
    {
        private readonly List<Resource> rows;

        private readonly ResourceCatalog catalog;

        internal ResourceCatalogEntries(ResourceCatalog catalog)
        {
            this.catalog = catalog;
            rows = catalog.resources;
        }

        internal (int index, RegistrationChange change) RegisterLocalFile(string source, Func<string> chooseFolder = null)
        {
            var reference = ResourceAssetImporter.FindOrImport(source, rows, chooseFolder);
            return register(reference, source, fromLocalFile: true);
        }

        internal (int index, RegistrationChange change) RegisterProjectAsset(Object asset)
        {
            string path = AssetDatabase.GetAssetPath(asset);
            return register(ResourceFiles.ReferenceFor(asset), ResourceFiles.PhysicalSourcePath(path), fromLocalFile: false);
        }

        private (int index, RegistrationChange change) register(ResourceAssetReference reference, string source, bool fromLocalFile)
        {
            int index = rows.FindIndex(matchesReference);
            if (index >= 0)
            {
                Resource existing = rows[index];
                if (!fromLocalFile || !string.IsNullOrEmpty(existing.original_address))
                    return (index, RegistrationChange.NONE);
                existing.SetOriginalPath(source);
                rows[index] = existing;
                return (index, RegistrationChange.SOURCE_RECORDED);
            }

            int missing = fromLocalFile ? rows.FindIndex(isMissingSource) : -1;
            Resource added = missing >= 0 ? rows[missing] : new Resource { memoryUnit = ResourceSize.MB };
            if (missing >= 0)
            {
                replaceReference(added.resource, reference);
            }
            added.resource = reference;
            if (catalog.GetIsSceneCatalog() && string.IsNullOrEmpty(added.key))
                added.key = UniqueName(ResourceFiles.FileStem(ResourceFiles.ExistingPath(reference.guid)), keyExists);
            added.SetOriginalPath(source);
            added.ClearSize();
            added.loadKey = "";
            if (missing >= 0)
                rows[missing] = added;
            else
                rows.Add(added);
            return (missing >= 0 ? missing : rows.Count - 1, RegistrationChange.ASSET_REGISTERED);

            bool matchesReference(Resource row)
            {
                return row.resource.Equals(reference);
            }

            bool isMissingSource(Resource row)
            {
                return row.resource.localFileId == 0 && ResourceFiles.SameSource(row.original_address, source) && ResourceFiles.ExistingPath(row.resource.guid) == null;
            }
        }

        private bool keyExists(string value)
        {
            foreach (var row in rows)
                if (row.key == value) return true;
            return false;
        }

        internal static string UniqueName(string stem, Func<string, bool> exists)
        {
            if (string.IsNullOrWhiteSpace(stem)) stem = "Resource";
            string name = stem;
            for (int suffix = 2; exists(name); suffix++) name = stem + " " + suffix;
            return name;
        }

        internal void SetProjectAsset(int index, Object asset)
        {
            var reference = ResourceFiles.ReferenceFor(asset);
            var row = rows[index];
            if (reference.Equals(row.resource)) return;
            if (rows.Exists(matchesReference))
                throw new ArgumentException("This asset already belongs to the scene.");
            replaceReference(row.resource, reference);
            row.resource = reference;
            row.SetOriginalPath(ResourceFiles.PhysicalSourcePath(AssetDatabase.GetAssetPath(asset)));
            row.loadKey = "";
            row.ClearSize();
            rows[index] = row;

            bool matchesReference(Resource other)
            {
                return other.resource.Equals(reference);
            }
        }

        private void replaceReference(ResourceAssetReference previous, ResourceAssetReference next)
        {
            foreach (var group in catalog.groups.nodes)
            {
                int index = group.members.IndexOf(previous);
                if (index >= 0) group.members[index] = next;
            }
        }

        internal bool UpdateAddressables(int index, string address, string label, string group)
        {
            Resource row = rows[index];
            bool addressChanged = (row.address ?? "") != (address ?? "");
            bool groupChanged = (row.group ?? "") != (group ?? "");
            if (addressChanged || groupChanged || (row.label ?? "") != (label ?? ""))
                row.loadKey = "";
            row.address = address;
            row.label = label;
            row.group = group;
            rows[index] = row;
            if (!addressChanged && !groupChanged)
                return false;

            // 이전 JSON의 서브 에셋들은 부모 파일의 주소와 그룹을 공유하고 개별 라벨을 유지합니다.
            for (int i = 0; i < rows.Count; i++)
            {
                Resource sibling = rows[i];
                if (i == index || !string.Equals(sibling.resource.guid, row.resource.guid, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (addressChanged) sibling.address = address;
                if (groupChanged) sibling.group = group;
                sibling.loadKey = "";
                rows[i] = sibling;
            }
            return true;
        }
    }
}
