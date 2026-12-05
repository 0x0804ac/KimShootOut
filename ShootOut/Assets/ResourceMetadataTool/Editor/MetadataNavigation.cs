using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace ResourceMetadataTool.Editor
{
    [Serializable]
    internal struct MetadataSelection : IEquatable<MetadataSelection>
    {
        public string group;
        public ResourceAssetReference asset;

        internal bool GetIsAsset()
        {
            return !string.IsNullOrEmpty(asset.guid);
        }

        internal static MetadataSelection Group(string name)
        {
            return new() { group = name };
        }

        internal static MetadataSelection Asset(string group, ResourceAssetReference asset)
        {
            return new() { group = group, asset = asset };
        }

        public bool Equals(MetadataSelection other)
        {
            return (group ?? "") == (other.group ?? "") &&
                GetIsAsset() == other.GetIsAsset() && (!GetIsAsset() || asset.Equals(other.asset));
        }

        public override bool Equals(object other)
        {
            return other is MetadataSelection item && Equals(item);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(group ?? "", GetIsAsset() ? asset.GetHashCode() : 0);
        }
    }

    [Serializable]
    internal sealed class MetadataNavigation
    {
        [Serializable]
        private struct FileLocation
        {
            public string path;
            public string guid;
            public MetadataSelection selection;
        }

        [SerializeField] private List<MetadataSelection> previous = new();
        [SerializeField] private List<FileLocation> files = new();

        internal bool GetHasPrevious()
        {
            return previous.Count > 0;
        }

        internal bool GetHasPreviousFile()
        {
            return files.Count > 0;
        }

        internal static bool IsBackShortcut(KeyDownEvent key)
        {
            if (key.ctrlKey || key.commandKey || key.shiftKey) return false;
            if (key.altKey) return key.keyCode == KeyCode.LeftArrow;
            if (key.keyCode != KeyCode.Backspace) return false;
            for (var target = key.target as VisualElement; target != null; target = target.parent)
                if (target.ClassListContains(TextInputBaseField<string>.ussClassName)) return false;
            return true;
        }

        internal void Record(MetadataSelection current, MetadataSelection next)
        {
            if (!current.Equals(next)) previous.Add(current);
        }

        internal MetadataSelection Pop()
        {
            int last = previous.Count - 1;
            var next = previous[last];
            previous.RemoveAt(last);
            return next;
        }

        internal void ClearSelections()
        {
            previous.Clear();
        }

        internal void ClearFiles()
        {
            files.Clear();
        }

        internal void RecordFile(string path, string guid, MetadataSelection selected)
        {
            if (!string.IsNullOrEmpty(path))
                files.Add(new FileLocation { path = path, guid = guid, selection = selected });
        }

        internal bool TryReturnToFile(Func<string, MetadataSelection, bool> open)
        {
            while (GetHasPreviousFile())
            {
                int last = files.Count - 1;
                var file = files[last];
                string path = ResourceFiles.ExistingPath(file.guid) ?? file.path;
                if (File.Exists(path))
                {
                    if (open(path, file.selection)) files.RemoveAt(last);
                    return true;
                }
                files.RemoveAt(last);
            }
            return false;
        }

        internal void Reconcile(Func<MetadataSelection, bool> exists, MetadataSelection current)
        {
            previous.RemoveAll(isMissing);
            while (GetHasPrevious() && previous[previous.Count - 1].Equals(current)) Pop();

            bool isMissing(MetadataSelection item)
            {
                return !exists(item);
            }
        }

        internal void RenameGroup(string oldName, string newName)
        {
            for (int i = 0; i < previous.Count; i++)
            {
                var item = previous[i];
                if (item.group != oldName) continue;
                item.group = newName;
                previous[i] = item;
            }
        }

        internal void RebindAsset(ResourceAssetReference before, MetadataSelection after)
        {
            for (int i = 0; i < previous.Count; i++)
                if (previous[i].GetIsAsset() && previous[i].asset.Equals(before)) previous[i] = after;
        }
    }
}
