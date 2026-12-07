using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

internal sealed class GameBootstrap
{
    private ResourceManager resources;
    private TextAsset catalog;
    private string group;

    internal async Task Init(ResourceManager resources, TextAsset sceneCatalog, CancellationToken cancellation)
    {
        this.resources = resources;
        catalog = sceneCatalog;
        if (catalog == null)
        {
            return;
        }

        await resources.UseCatalogAsync(catalog, cancellation);
        cancellation.ThrowIfCancellationRequested();
        group = resources.GetSceneAddress();
        await resources.LoadGroupResourceAsync<Object>(group);
    }

    internal Task ShutdownAsync()
    {
        if (group == null)
        {
            return Task.CompletedTask;
        }
        string releasedGroup = group;
        group = null;
        return resources.ReleaseSceneGroupAsync(catalog, releasedGroup);
    }
}
