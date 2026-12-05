using System;
using System.Threading.Tasks;
using ResourceMetadataTool;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;
using Object = UnityEngine.Object;

internal static class ResourceAssetLoader
{
    internal static async Task<LoadedResource> LoadAsync(Resource row, Type assetType)
    {
        if (!string.IsNullOrEmpty(row.loadKey)) return await loadAddressableAsync(row, assetType);
        var request = Resources.LoadAsync(row.GetResourcesKey(), assetType);
        await request;
        if (request.asset == null) throw new InvalidOperationException("Resource was not found: " + row.GetResourcesKey());
        return new LoadedResource(request.asset);
    }

    private static async Task<LoadedResource> loadAddressableAsync(Resource row, Type type)
    {
        string guidKey = row.resource.guid;
        if (row.resource.localFileId != 0) guidKey += "[" + row.assetName + "]";
        var location = await findLocationAsync(guidKey, type);
        if (location == null && guidKey != row.loadKey) location = await findLocationAsync(row.loadKey, type);
        if (location == null) throw new InvalidOperationException("Expected one Addressables location for " + row.loadKey);
        var handle = Addressables.LoadAssetAsync<Object>(location);
        try { return new LoadedResource(await resultAsync(handle), releaseHandle);

            void releaseHandle()
            {
                release(handle);
            } }
        catch { release(handle); throw; }
    }

    private static async Task<IResourceLocation> findLocationAsync(string key, Type type)
    {
        var locations = Addressables.LoadResourceLocationsAsync(key, type);
        try
        {
            var matches = await resultAsync(locations);
            return matches != null && matches.Count == 1 ? matches[0] : null;
        }
        finally { release(locations); }
    }

    private static Task<T> resultAsync<T>(AsyncOperationHandle<T> handle)
    {
        var result = new TaskCompletionSource<T>();

        void complete(AsyncOperationHandle<T> operation)
        {
            if (operation.Status == AsyncOperationStatus.Succeeded) result.TrySetResult(operation.Result);
            else result.TrySetException(operation.OperationException ?? new InvalidOperationException("Addressables load failed."));
        }
        if (handle.IsDone) complete(handle);
        else handle.Completed += complete;
        return result.Task;
    }

    private static void release<T>(AsyncOperationHandle<T> handle)
    {
        if (handle.IsValid()) Addressables.Release(handle);
    }

    internal static async Task CollectUnusedAsync()
    {
        await Resources.UnloadUnusedAssets();
    }
}
