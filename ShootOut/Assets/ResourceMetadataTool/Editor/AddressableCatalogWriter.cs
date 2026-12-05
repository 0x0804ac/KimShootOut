using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;

#if RESOURCE_METADATA_ADDRESSABLES
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
#endif

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("ResourceMetadataTool.Tests.Editor")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("ShootOut.Resources.Tests")]

#if RESOURCE_METADATA_ADDRESSABLES
namespace ResourceMetadataTool.Editor
{
    internal sealed class AddressableCatalogWriter
    {
        private readonly ResourceCatalog draft;
        private readonly List<string> notes;
        private readonly List<EntryBackup> backups = new List<EntryBackup>();
        private readonly HashSet<string> newGlobalLabels = new HashSet<string>(StringComparer.Ordinal);
        private AddressableAssetSettings settings;

        private AddressableCatalogWriter(ResourceCatalog draft, AddressableAssetSettings settings, List<string> notes)
        {
            this.draft = draft;
            this.settings = settings;
            this.notes = notes;
        }

        internal static int ApplyAndWrite(ResourceCatalog draft, AddressableAssetSettings settings,
            Action writeJson, List<string> notes)
        {
            return new AddressableCatalogWriter(draft, settings, notes).commit(writeJson);
        }

        private int commit(Action writeJson)
        {
            var byGuid = AddressableLoadKeys.ByFile(draft);
            var history = draft.addressableState.ToDictionary(getStateGuid, StringComparer.OrdinalIgnoreCase);
            draft.addressableState.RemoveAll(isObsoleteState);
            int applied = 0;
            try
            {
                foreach (var rows in byGuid)
                {
                    history.TryGetValue(rows.Key, out AddressableState previous);
                    if (applyFile(rows, previous))
                        applied++;
                }
                saveChangedAssets();
                writeJson();
                return applied;
            }
            catch
            {
                rollback();
                throw;
            }

            bool isObsoleteState(AddressableState state)
            {
                return !byGuid.Contains(state.guid);
            }
        }

        private static string getStateGuid(AddressableState state)
        {
            return state.guid;
        }

        private bool applyFile(IGrouping<string, int> indices, AddressableState previous)
        {
            var addresses = new HashSet<string>(StringComparer.Ordinal);
            var labels = new HashSet<string>(StringComparer.Ordinal);
            var groups = new HashSet<string>(StringComparer.Ordinal);
            foreach (int index in indices)
            {
                var row = draft.resources[index];
                string address = row.address?.Trim();
                string label = row.label?.Trim();
                if (!string.IsNullOrEmpty(address)) addresses.Add(address);
                if (!string.IsNullOrEmpty(label)) labels.Add(label);
                if (!string.IsNullOrEmpty(row.group)) groups.Add(row.group);
            }
            if (groups.Count > 1)
                throw new InvalidOperationException(ResourceEditorText.Get("Specify one Addressables group per asset file."));
            bool requested = addresses.Count > 0 || labels.Count > 0 || groups.Count > 0 ||
                (previous == null && needsAddressableLoadKey(indices));
            if (!requested && previous == null) return false;

            string guid = indices.Key;
            string path = ResourceFiles.ExistingPath(guid);
            string reason = ineligibleReason(path, addresses);
            if (reason != null)
            {
                notes.Add((path ?? guid) + " — " + reason);
                return false;
            }

            var entry = getWritableEntry(guid, path, groups.FirstOrDefault(), requested, previous);
            if (entry == null)
                return false;
            var state = previous ?? new AddressableState { guid = guid };
            applyAddress(entry, addresses.FirstOrDefault(), path, state);
            applyLabels(entry, labels, state);
            draft.addressableState.Remove(previous);
            if (!string.IsNullOrEmpty(state.lastAddress) || state.addedLabels.Count > 0)
                draft.addressableState.Add(state);
            AddressableLoadKeys.Populate(draft, indices, path, entry.address, notes);
            return true;
        }

        private bool needsAddressableLoadKey(IEnumerable<int> indices)
        {
            foreach (int index in indices)
            {
                var row = draft.resources[index];
                if (row.hasLoadMemory && row.GetResourcesKey() == null) return true;
            }
            return false;
        }

        private AddressableAssetEntry getWritableEntry(string guid, string path, string groupName, bool requested, AddressableState previous)
        {
            if (settings == null)
                settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            if (settings == null)
                throw new InvalidOperationException(ResourceEditorText.Get("The Addressables project settings could not be created."));

            var entry = settings.FindAssetEntry(guid, false);
            if (entry == null && !requested)
            {
                draft.addressableState.Remove(previous);
                return null;
            }
            var inherited = entry ?? settings.FindAssetEntry(guid, true);
            var group = groupName == null ? inherited?.parentGroup ?? settings.DefaultGroup : settings.FindGroup(groupName);
            if (groupName != null && (group == null || group.ReadOnly))
                throw new InvalidOperationException(ResourceEditorText.Format("No editable Addressables group named “{0}” was found.", groupName));
            if (group == null || group.ReadOnly || (entry != null && (entry.ReadOnly || entry.parentGroup.ReadOnly)))
            {
                notes.Add(path + " — " + ResourceEditorText.Get("An editable Addressables group is required."));
                return null;
            }

            backups.Add(new EntryBackup(guid, group, entry));
            if (entry == null)
            {
                entry = createEntry(guid, group, inherited);
                if (entry == null)
                    notes.Add(path + " — " + ResourceEditorText.Get("Addressables could not register this asset."));
            }
            else if (entry.parentGroup != group)
                settings.MoveEntry(entry, group);
            return entry;
        }

        private AddressableAssetEntry createEntry(string guid, AddressableAssetGroup group, AddressableAssetEntry inherited)
        {
            string address = inherited?.address;
            string[] labels = inherited?.labels.ToArray() ?? Array.Empty<string>();
            var entry = settings.CreateOrMoveEntry(guid, group, false, true);
            if (entry == null) return null;
            if (!string.IsNullOrEmpty(address))
                entry.SetAddress(address, true);
            foreach (string label in labels)
                entry.SetLabel(label, true, false, true);
            return entry;
        }

        private void rollback()
        {
            for (int i = backups.Count - 1; i >= 0; i--)
                backups[i].Restore(settings);
            foreach (string label in newGlobalLabels)
                settings.RemoveLabel(label, true);
            saveChangedAssets();
        }

        private static string ineligibleReason(string path, HashSet<string> addresses)
        {
            if (addresses.Count > 1)
                return ResourceEditorText.Get("This file has multiple addresses. Enter the same file address for each of its entries.");
            if (addresses.Count == 1 && AddressableLoadKeys.HasBrackets(addresses.First()))
                return ResourceEditorText.Get("Square brackets are reserved for sub-asset keys. Enter only the parent address.");
            if (string.IsNullOrEmpty(path))
                return ResourceEditorText.Get("The asset was not found. Only its metadata will be saved.");
            if (!path.StartsWith("Assets/", StringComparison.Ordinal) && !path.StartsWith("Packages/", StringComparison.Ordinal))
                return ResourceEditorText.Get("Only project and package assets can be registered with Addressables.");
            string segments = "/" + path + "/";
            foreach (string folder in new[] { "/Editor/", "/Resources/", "/Assets/Editor Default Resources/", "/Assets/StreamingAssets/", "/Assets/Gizmos/" })
                if (segments.IndexOf(folder, StringComparison.OrdinalIgnoreCase) >= 0)
                    return ResourceEditorText.Get("This folder is reserved by Unity. The file will stay in place and only its metadata will be saved.");
            Type type = AssetDatabase.GetMainAssetTypeAtPath(path);
            if (type == null || type == typeof(MonoScript) ||
                (!AssetDatabase.IsValidFolder(path) && type.Assembly == typeof(MonoScript).Assembly && type != typeof(SceneAsset)))
                return ResourceEditorText.Get("This Editor asset type cannot be registered with Addressables for a build.");
            if (type == typeof(SceneAsset) && EditorBuildSettings.scenes.Any(isEnabledScene))
                return ResourceEditorText.Get("This scene is in the build scene list. Remove it from that list before managing it with Addressables.");
            return null;

            bool isEnabledScene(EditorBuildSettingsScene s)
            {
                return s.enabled && s.path == path;
            }
        }

        private static void applyAddress(AddressableAssetEntry entry, string desired, string path, AddressableState state)
        {
            if (!string.IsNullOrEmpty(desired))
            {
                if (entry.address != desired)
                {
                    if (string.IsNullOrEmpty(state.lastAddress) || state.lastAddress != entry.address)
                        state.restoreAddress = entry.address;
                    entry.SetAddress(desired, true);
                    if (entry.address != desired)
                        throw new InvalidOperationException(ResourceEditorText.Format("The address could not be applied to {0}.", path));
                    state.lastAddress = desired;
                }
                return;
            }
            if (!string.IsNullOrEmpty(state.lastAddress) && entry.address == state.lastAddress)
                entry.SetAddress(string.IsNullOrEmpty(state.restoreAddress) ? path : state.restoreAddress, true);
            state.lastAddress = "";
            state.restoreAddress = "";
        }

        private void applyLabels(AddressableAssetEntry entry, HashSet<string> desired, AddressableState state)
        {
            var owned = new HashSet<string>(state.addedLabels, StringComparer.Ordinal);
            foreach (string old in owned)
                if (!desired.Contains(old) && entry.labels.Contains(old))
                    entry.SetLabel(old, false, false, true);
            owned.IntersectWith(desired);
            foreach (string name in desired)
            {
                if (!settings.GetLabels().Contains(name))
                {
                    newGlobalLabels.Add(name);
                    settings.AddLabel(name, true);
                    if (!settings.GetLabels().Contains(name))
                        throw new InvalidOperationException(ResourceEditorText.Format("The label “{0}” could not be added to the Addressables label table.", name));
                }
                if (!entry.labels.Contains(name))
                {
                    entry.SetLabel(name, true, false, true);
                    if (!entry.labels.Contains(name))
                        throw new InvalidOperationException(ResourceEditorText.Format("The label “{0}” could not be applied.", name));
                    owned.Add(name);
                }
            }
            state.addedLabels = owned.ToList();
            state.addedLabels.Sort(StringComparer.Ordinal);
        }

        private void saveChangedAssets()
        {
            if (settings == null || backups.Count == 0)
                return;
            var affectedGroups = from backup in backups
                                 from affected in new[] { backup.targetGroup, backup.originalGroup }
                                 where affected != null
                                 select affected;
            foreach (var group in affectedGroups.Distinct())
                AssetDatabase.SaveAssetIfDirty(group);
            AssetDatabase.SaveAssetIfDirty(settings);
        }

        private sealed class EntryBackup
        {
            internal readonly AddressableAssetGroup targetGroup;
            internal readonly AddressableAssetGroup originalGroup;
            private readonly string guid;
            private readonly string address;
            private readonly HashSet<string> labels;

            internal EntryBackup(string guid, AddressableAssetGroup group, AddressableAssetEntry entry)
            {
                this.guid = guid;
                targetGroup = group;
                originalGroup = entry?.parentGroup;
                if (entry == null)
                    return;
                address = entry.address;
                labels = new HashSet<string>(entry.labels, StringComparer.Ordinal);
            }

            internal void Restore(AddressableAssetSettings settings)
            {
                var entry = settings.FindAssetEntry(guid, false);
                if (entry == null)
                    return;
                if (labels == null)
                {
                    settings.RemoveAssetEntry(guid, true);
                    return;
                }
                if (entry.parentGroup != originalGroup)
                    settings.MoveEntry(entry, originalGroup);
                if (entry.address != address)
                    entry.SetAddress(address, true);
                foreach (string name in entry.labels.Except(labels).ToArray())
                    entry.SetLabel(name, false, false, true);
                foreach (string name in labels.Except(entry.labels).ToArray())
                    entry.SetLabel(name, true, true, true);
            }
        }
    }
}
#endif
