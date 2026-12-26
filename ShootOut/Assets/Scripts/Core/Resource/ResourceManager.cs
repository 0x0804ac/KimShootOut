using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ShootOut.Core.Resources
{
    public sealed class ResourceManager : CoreSystem<ResourceManager>
    {
        private const int MaxLoads = 4;
        private readonly SemaphoreSlim slots = new(MaxLoads, MaxLoads);
        private readonly Dictionary<TextAsset, ResourceConfig> catalogs = new();
        private readonly Dictionary<(TextAsset config, string name), ResourceGroup> groups = new();
        private readonly HashSet<IDisposable> leases = new();
        private CancellationTokenSource lifetime = new();

        [UnityEngine.Scripting.Preserve]
        private ResourceManager()
        {
        }

        internal void ClearCatalogs(UnityEngine.SceneManagement.Scene scene)
        {
            catalogs.Clear();
        }

        public async Task<ResourceLease<T>> LoadAsync<T>(string address, CancellationToken cancellation = default)
            where T : Object
        {
            var current = lifetime.Token;
            await slots.WaitAsync(cancellation);
            try
            {
                current.ThrowIfCancellationRequested();
                return await loadAssetAsync<T>(address, cancellation);
            }
            finally
            {
                slots.Release();
            }
        }

        private async Task<ResourceLease<T>> loadAssetAsync<T>(string address, CancellationToken cancellation)
            where T : Object
        {
            cancellation.ThrowIfCancellationRequested();
            var current = lifetime.Token;
            var handle = Addressables.LoadAssetAsync<T>(address);
            try
            {
                T asset = await handle.Task;
                current.ThrowIfCancellationRequested();
                cancellation.ThrowIfCancellationRequested();

                if (handle.Status != AsyncOperationStatus.Succeeded || asset == null)
                {
                    throw handle.OperationException ?? new InvalidOperationException($"Failed to load '{address}'.");
                }
                var lease = new ResourceLease<T>(asset, handle, removeLease);
                leases.Add(lease);
                return lease;
            }
            catch
            {
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
                throw;
            }
        }

        private void removeLease(IDisposable lease)
        {
            leases.Remove(lease);
        }

        public async Task<ResourceGroupLease> AcquireGroupAsync(TextAsset config, string name, CancellationToken cancellation = default)
        {
            cancellation.ThrowIfCancellationRequested();
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            if (!groups.TryGetValue((config, name), out ResourceGroup group))
            {
                if (!catalogs.TryGetValue(config, out ResourceConfig catalog))
                {
                    catalog = ResourceConfig.Read(config);
                    catalogs.Add(config, catalog);
                }
                var entries = catalog.GetEntries(name);
                group = new ResourceGroup(config, name, entries.Length);
                groups.Add((config, name), group);
                group.loading = loadEntriesAsync(group, entries);
            }

            group.users++;
            try
            {
                // 대기자 한 명의 취소는 다른 대기자의 로딩을 취소하지 않는다.
                if (!group.loading.IsCompleted && cancellation.CanBeCanceled)
                {
                    var cancelled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                    using var registration = cancellation.Register(delegate { cancelled.TrySetResult(true); });
                    await Task.WhenAny(group.loading, cancelled.Task);
                    cancellation.ThrowIfCancellationRequested();
                }
                await group.loading;
                cancellation.ThrowIfCancellationRequested();
                if (group.stop.IsCancellationRequested)
                {
                    throw new OperationCanceledException();
                }
                return new ResourceGroupLease(group, releaseGroup);
            }
            catch
            {
                releaseGroup(group);
                throw;
            }
        }

        private async Task loadEntriesAsync(ResourceGroup group, ResourceConfig.Entry[] entries)
        {
            var cancellation = group.stop.Token;
            int next = 0;
            async Task loadWorker()
            {
                // Unity 메인 스레드에서 다음 항목을 배정한다.
                while (next < entries.Length)
                {
                    int index = next++;
                    var entry = entries[index];
                    await slots.WaitAsync(cancellation);
                    try
                    {
                        cancellation.ThrowIfCancellationRequested();
                        if (string.IsNullOrEmpty(entry.loadKey))
                        {
                            var request = UnityEngine.Resources.LoadAsync<Object>(entry.GetResourcesPath());
                            await request;
                            cancellation.ThrowIfCancellationRequested();
                            group.Add(index, entry.key, request.asset);
                        }
                        else
                        {
                            string address = await getAddressAsync(entry);
                            var lease = await loadAssetAsync<Object>(address, cancellation);
                            group.Add(index, entry.key, lease.GetValue(), lease);
                        }
                    }
                    catch
                    {
                        next = entries.Length;
                        throw;
                    }
                    finally
                    {
                        slots.Release();
                    }
                }
            }

            if (entries.Length == 1)
            {
                await loadWorker();
                return;
            }
            var workers = new Task[Math.Min(MaxLoads, entries.Length)];
            for (int i = 0; i < workers.Length; i++)
            {
                workers[i] = loadWorker();
            }
            await Task.WhenAll(workers);
        }

        private static async Task<string> getAddressAsync(ResourceConfig.Entry entry)
        {
            // 에디터에서 주소가 변경된 경우에도 같은 에셋을 찾을 수 있도록 GUID를 우선합니다.
            string guid = entry.GetGuidKey();
            if (string.IsNullOrEmpty(guid))
            {
                return entry.loadKey;
            }

            var locations = Addressables.LoadResourceLocationsAsync(guid, typeof(Object));
            try
            {
                var matches = await locations.Task;
                return matches?.Count == 1 ? guid : entry.loadKey;
            }
            finally
            {
                Addressables.Release(locations);
            }
        }

        private void releaseGroup(ResourceGroup group)
        {
            if (group == null || !groups.TryGetValue(group.id, out ResourceGroup current) || group != current)
            {
                return;
            }

            group.users--;
            if (group.users == 0)
            {
                groups.Remove(group.id);
                group.Clear();
            }
        }

        public override void Dispose()
        {
            Application.quitting -= Dispose;
            SceneManager.sceneUnloaded -= ClearCatalogs;
            catalogs.Clear();
            lifetime.Cancel();
            lifetime.Dispose();
            lifetime = new CancellationTokenSource();

            var retiring = new List<ResourceGroup>(groups.Values);
            groups.Clear();
            foreach (var group in retiring)
            {
                group.Clear();
            }
            foreach (var lease in new List<IDisposable>(leases))
            {
                lease.Dispose();
            }
        }
    }
}
