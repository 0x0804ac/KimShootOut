using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ShootOut.Core.Resources
{
    public sealed class ResourceGroup
    {
        internal readonly (TextAsset config, string name) id;
        internal readonly CancellationTokenSource stop = new();
        internal Task loading;
        internal int users;

        private readonly Dictionary<string, Object> assets = new();
        private readonly Object[] orderedAssets;
        private readonly List<IDisposable> leases = new();

        internal ResourceGroup(TextAsset config, string name, int count)
        {
            id = (config, name);
            orderedAssets = new Object[count];
        }

        internal void Add(int index, string key, Object asset, IDisposable lease = null)
        {
            if (stop.IsCancellationRequested)
            {
                lease?.Dispose();
                throw new OperationCanceledException();
            }
            if (lease != null)
            {
                leases.Add(lease);
            }
            if (asset == null)
            {
                throw new InvalidOperationException($"Failed to load '{key}' in '{id.name}'.");
            }

            assets.Add(key, asset);
            orderedAssets[index] = asset;
        }

        public T GetResource<T>(string key) where T : Object
        {
            return (T)assets[key];
        }

        // 스테이지 카드처럼 등록 순서가 중요한 리소스는 .resmeta 순서대로 반환합니다.
        public T[] GetResources<T>() where T : Object
        {
            var result = new T[orderedAssets.Length];
            for (int i = 0; i < result.Length; i++)
            {
                result[i] = (T)orderedAssets[i];
            }
            return result;
        }

        internal void Clear()
        {
            assets.Clear();
            stop.Cancel();
            stop.Dispose();
            Array.Clear(orderedAssets, 0, orderedAssets.Length);
            foreach (var lease in leases)
            {
                lease.Dispose();
            }
            leases.Clear();
        }
    }
}
