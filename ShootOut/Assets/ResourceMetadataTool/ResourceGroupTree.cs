using System;
using System.Collections.Generic;
using System.Linq;

namespace ResourceMetadataTool
{
    [Serializable]
    public sealed class ResourceGroupNode
    {
        public string name;
        public int priority;
        public int parentIndex;
        public int endExclusive;
        public List<ResourceAssetReference> members = new List<ResourceAssetReference>();
    }

    [Serializable]
    public sealed class ResourceGroupTree
    {
        public const string SHARED = "Shared";
        // Preorder layout. Every descendant of node i lies in [i + 1, endExclusive).
        public List<ResourceGroupNode> nodes = new List<ResourceGroupNode>();

        public static string Normalize(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("A scene or group name is required.");
            string[] segments = path.Replace('\\', '/').Split('/');
            for (int i = 0; i < segments.Length; i++)
            {
                segments[i] = segments[i].Trim();
                if (!validName(segments[i]))
                    throw new ArgumentException("Invalid scene/group path.");
            }
            return string.Join("/", segments);
        }

        private static bool validName(string name)
        {
            return !string.IsNullOrWhiteSpace(name) && name == name.Trim() && name != "." && name != ".." &&
            !name.Contains("/") && !name.Contains("\\") && !name.Any(char.IsControl);
        }

        public string[] Paths()
        {
            var paths = new string[nodes.Count];
            for (int i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                paths[i] = node.parentIndex < 0 ? node.name : paths[node.parentIndex] + "/" + node.name;
            }
            return paths;
        }

        public IEnumerable<string> PathsFor(ResourceAssetReference resource)
        {
            var paths = Paths();
            for (int i = 0; i < nodes.Count; i++)
                if (nodes[i].members.Contains(resource))
                    yield return paths[i];
        }

        public int Find(string path)
        {
            string[] parts = Normalize(path).Split('/');
            int index = 0;
            int limit = nodes.Count;
            foreach (string part in parts)
            {
                while (index < limit && nodes[index].name != part)
                    index = nodes[index].endExclusive;
                if (index == limit) return -1;
                limit = nodes[index++].endExclusive;
            }
            return index - 1;
        }

        public IEnumerable<ResourceAssetReference> Members(string path)
        {
            int start = Find(path);
            if (start < 0) throw new KeyNotFoundException(path);
            var seen = new HashSet<ResourceAssetReference>();
            for (int i = start; i < nodes[start].endExclusive; i++)
                foreach (var resource in nodes[i].members)
                    if (seen.Add(resource)) yield return resource;
        }

        public void Assign(ResourceAssetReference resource, IEnumerable<string> paths)
        {
            var groups = copyMemberships();
            foreach (var members in groups.Values) members.Remove(resource);
            foreach (string path in paths.Select(Normalize).Distinct(StringComparer.Ordinal))
                membersAt(groups, path).Add(resource);
            rebuild(groups);
        }

        internal void EnsureAssigned(IEnumerable<Resource> rows)
        {
            var known = new HashSet<ResourceAssetReference>(from node in nodes from member in node.members select member);
            var missing = (from row in rows where !known.Contains(row.resource) select row.resource).ToList();
            if (missing.Count == 0) return;
            var groups = copyMemberships();
            membersAt(groups, SHARED).AddRange(missing);
            rebuild(groups);
        }

        internal bool IsValid(HashSet<ResourceAssetReference> resources)
        {
            if (nodes == null) return false;
            var ancestors = new Stack<int>();
            var names = new HashSet<(int, string)>();
            for (int i = 0; i < nodes.Count; i++)
            {
                while (ancestors.Count > 0 && nodes[ancestors.Peek()].endExclusive == i) ancestors.Pop();
                int parent = ancestors.Count == 0 ? -1 : ancestors.Peek();
                var node = nodes[i];
                if (node == null || node.parentIndex != parent || node.endExclusive <= i ||
                    node.endExclusive > (parent < 0 ? nodes.Count : nodes[parent].endExclusive) ||
                    !validName(node.name) ||
                    !names.Add((parent, node.name)) || node.members == null ||
                    node.members.Any(isUnknownMember) || node.members.Distinct().Count() != node.members.Count)
                    return false;
                ancestors.Push(i);

                bool isUnknownMember(ResourceAssetReference member)
                {
                    return !resources.Contains(member);
                }
            }
            return true;
        }

        private Dictionary<string, List<ResourceAssetReference>> copyMemberships()
        {
            var groups = new Dictionary<string, List<ResourceAssetReference>>(StringComparer.Ordinal);
            string[] paths = Paths();
            for (int i = 0; i < nodes.Count; i++)
                if (nodes[i].members.Count > 0)
                    groups.Add(paths[i], new List<ResourceAssetReference>(nodes[i].members));
            return groups;
        }

        private static List<ResourceAssetReference> membersAt(Dictionary<string, List<ResourceAssetReference>> groups, string path)
        {
            if (!groups.TryGetValue(path, out var members))
                groups.Add(path, members = new List<ResourceAssetReference>());
            return members;
        }

        private void rebuild(Dictionary<string, List<ResourceAssetReference>> groups)
        {
            var paths = new HashSet<string>(StringComparer.Ordinal);
            foreach (var group in groups)
            {
                if (group.Value.Count == 0) continue;
                string path = group.Key;
                while (paths.Add(path))
                {
                    int slash = path.LastIndexOf('/');
                    if (slash < 0) break;
                    path = path.Substring(0, slash);
                }
            }

            var indices = new Dictionary<string, int>(StringComparer.Ordinal);
            var result = new List<ResourceGroupNode>(paths.Count);
            // Sorting segments (ancestors first) keeps sibling names such as UI and UI-2 in separate subtrees.
            foreach (string path in paths.OrderBy(getPathSortKey, StringComparer.Ordinal))
            {
                int slash = path.LastIndexOf('/');
                indices.Add(path, result.Count);
                result.Add(new ResourceGroupNode {
                    name = path.Substring(slash + 1), parentIndex = slash < 0 ? -1 : indices[path.Substring(0, slash)],
                    endExclusive = result.Count + 1, members = membersAt(groups, path)
                });
            }
            for (int i = result.Count - 1; i >= 0; i--)
            {
                int parent = result[i].parentIndex;
                if (parent >= 0) result[parent].endExclusive = Math.Max(result[parent].endExclusive, result[i].endExclusive);
            }
            nodes = result;
        }

        private static string getPathSortKey(string value)
        {
            return value.Replace('/', '\0');
        }
    }
}
