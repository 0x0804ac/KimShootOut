using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using ResourceMetadataTool;
using UnityEngine;
using UnityEngine.SceneManagement;

using Object = UnityEngine.Object;



public sealed class ResourceManager : Singleton<ResourceManager>
{
    private readonly ResourcePriorities priorities = new ResourcePriorities();
    private ResourceMemoryCost? memoryLimits;
    private ResourceCatalogSession session;
    private TextAsset activeMetadata;

    [UnityEngine.Scripting.Preserve]
    private ResourceManager() { }

    private ResourceCatalogSession GetCurrent()
    {
        if (session == null)
        {
            LoadCatalogFromResources(ResourceCatalog.DEFAULT_RESOURCES_KEY);
        }
        return session;
    }

    public string GetSceneAddress()
    {
        return GetCurrent().GetCatalog().GetSceneAddress();
    }

    public IReadOnlyList<string> GetRelatedScenes()
    {
        return GetCurrent().GetCatalog().GetRelatedScenes();
    }

    public ResourceMemoryCost GetResidentMemory()
    {
        return session?.GetCache().GetResident() ?? default;
    }

    public ResourceMemoryCost GetAvailableMemory()
    {
        return availableMemory(GetResidentMemory());
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void resetPlaySession()
    {
        GetInstance().reset();
    }

    /// <summary>Reuses the current session when its metadata asset is selected again.</summary>
    public void UseCatalog(TextAsset metadata)
    {
        if (metadata != null && metadata == activeMetadata)
        {
            return;
        }
        Initialize(metadata);
    }

    public async Task UseCatalogAsync(TextAsset metadata, CancellationToken cancellation)
    {
        if (session != null && metadata != activeMetadata)
        {
            await session.GetCache().WaitForPendingLoadsAsync(cancellation);
        }
        cancellation.ThrowIfCancellationRequested();
        UseCatalog(metadata);
    }

    public async Task ReleaseSceneGroupAsync(TextAsset metadata, string group)
    {
        if (session == null || metadata != activeMetadata)
        {
            return;
        }

        ResourceCatalogSession previous = session;
        previous.GetGroups().Release(group);
        await previous.GetCache().WaitForPendingLoadsAsync(CancellationToken.None);
        if (session == previous && !previous.GetInUse())
        {
            SetSession(null);
        }
    }

    public void Initialize(TextAsset json)
    {
        if (json == null)
        {
            throw new ArgumentNullException(nameof(json));
        }
        Initialize(json.text);
        activeMetadata = json;
    }

    public void Initialize(string json)
    {
        var catalog = ResourceCatalog.FromJson(json);
        ensureCanReplaceCatalog();
        SetSession(new ResourceCatalogSession(catalog, availableMemory, priorities));
    }

    public void LoadCatalogFile(string path)
    {
        Initialize(File.ReadAllText(path));
    }

    /// <summary>Loads metadata by its path relative to a Resources folder, with or without the metadata extension.</summary>
    public void LoadCatalogFromResources(string resourcesKey)
    {
        if (string.IsNullOrWhiteSpace(resourcesKey))
        {
            throw new ArgumentException("A Resources path is required.", nameof(resourcesKey));
        }

        string key = resourcesKey.Trim().Replace('\\', '/');
        if (ResourceCatalog.IsMetadataPath(key) || string.Equals(Path.GetExtension(key), ".json", StringComparison.OrdinalIgnoreCase))
        {
            key = Path.ChangeExtension(key, null);
        }

        var metadata = Resources.Load<TextAsset>(key);
        if (metadata == null)
        {
            throw new FileNotFoundException($"Resource metadata '{key}' was not found in Resources.", key);
        }
        Initialize(metadata);
    }

    public IReadOnlyList<string> GetGroupNames()
    {
        return GetCurrent().GetCatalog().GetGroupNames();
    }

    public int GetGroupPriority(string group)
    {
        return GetCurrent().GetCatalog().GroupPriority(group);
    }

    public IReadOnlyList<Resource> GetGroupResources(string sceneGroup)
    {
        return GetCurrent().GetCatalog().Members(sceneGroup);
    }

    public IReadOnlyList<Resource> GetActiveSceneResources()
    {
        var scene = SceneManager.GetActiveScene();
        return GetCurrent().GetCatalog().MembersOfScene(scene.name, scene.path);
    }

    public void RegisterPriorityFunction(string name, Func<ResourcePriorityContext, int> function)
    {
        priorities.Register(name, function);
    }

    public bool UnregisterPriorityFunction(string name)
    {
        return priorities.Unregister(name);
    }

    public int GetResourcePriority(string sceneGroup, string key)
    {
        return GetCurrent().GetResourcePriority(sceneGroup, key);
    }

    public void SetMemoryLimits(ResourceMemoryCost budget)
    {
        if (budget.cpuBytes < 0 || budget.gpuBytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(budget));
        }
        memoryLimits = budget;
    }

    public ResourceMemoryCost GetRequiredMemory(string key)
    {
        return GetRequiredMemory(GetSceneAddress(), key);
    }

    public ResourceMemoryCost GetRequiredMemory(string sceneGroup, string key)
    {
        return GetCurrent().GetCatalog().RequiredMemory(sceneGroup, key);
    }

    public Task<ResourceLease<T>> AcquireResourceAsync<T>(string key) where T : Object
    {
        return AcquireResourceAsync<T>(GetSceneAddress(), key);
    }

    /// <summary>Disposing the lease makes the asset eligible for eviction when no other owner is using it.</summary>
    public Task<ResourceLease<T>> AcquireResourceAsync<T>(string sceneGroup, string key) where T : Object
    {
        return GetCurrent().AcquireAsync<T>(sceneGroup, key);
    }

    public static async void LoadGroupResource<T>(string groupLabelName) where T : Object
    {
        try
        {
            await GetInstance().LoadGroupResourceAsync<T>(groupLabelName);
        }
        catch (OperationCanceledException) { }
        catch (Exception error)
        {
            Debug.LogException(error);
        }
    }

    public Task LoadGroupResourceAsync<T>(string sceneGroup) where T : Object
    {
        return GetCurrent().GetGroups().LoadAsync<T>(sceneGroup);
    }

    public T GetResource<T>(string key) where T : Object
    {
        return GetCurrent().GetGroups().Get<T>(key);
    }

    public T GetResource<T>(string groupLabelName, string address) where T : Object
    {
        return GetCurrent().GetGroups().Get<T>(groupLabelName, address);
    }

    public void ReleaseGroupResource(string groupLabelName)
    {
        session?.GetGroups().Release(groupLabelName);
    }

    public Task TrimUnusedAsync()
    {
        return session?.GetCache().TrimAsync() ?? Task.CompletedTask;
    }

    private ResourceMemoryCost availableMemory(ResourceMemoryCost resident)
    {
        return MemoryProfiler.Available(resident, memoryLimits);
    }

    private void ensureCanReplaceCatalog()
    {
        if (session?.GetInUse() == true)
        {
            throw new InvalidOperationException("Release active resources before replacing the catalog.");
        }
    }

    private void SetSession(ResourceCatalogSession next)
    {
        var previous = session;
        session = next;
        activeMetadata = null;
        previous?.Dispose();
    }

    private void reset()
    {
        SetSession(null);
        memoryLimits = null;
        priorities.Clear();
    }
}
