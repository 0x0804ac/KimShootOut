using System;
using System.Collections.Generic;
using ResourceMetadataTool;

internal sealed class ResourcePriorities
{
    private readonly Dictionary<string, Func<ResourcePriorityContext, int>> functions = new(StringComparer.Ordinal);

    internal void Register(string name, Func<ResourcePriorityContext, int> function)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A priority function name is required.", nameof(name));
        }
        functions.Add(name.Trim(), function ?? throw new ArgumentNullException(nameof(function)));
    }

    internal bool Unregister(string name)
    {
        return functions.Remove(name?.Trim() ?? throw new ArgumentNullException(nameof(name)));
    }

    internal int Evaluate(ResourcePriorityContext context)
    {
        var asset = context.GetAsset();
        if (asset.priorityMode == ResourcePriorityMode.STATIC)
        {
            return asset.priority;
        }

        string name = asset.priorityFunction?.Trim();
        if (string.IsNullOrEmpty(name) || !functions.TryGetValue(name, out var evaluate))
        {
            throw new KeyNotFoundException("Priority function is not registered: " + name);
        }
        return evaluate(context);
    }

    internal void Clear()
    {
        functions.Clear();
    }
}
