using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System;

namespace ShootOut.Core.Pool
{
    public partial class PoolManager : CoreSystem<PoolManager>
    {

        private readonly Dictionary<System.Type, IPool> pools = new();

        PoolManager()
        {
        }

        public void RegisterPool<T>(T prefab) where T : PoolableObject
        {
            pools.Add(typeof(T), new Pool<T>(prefab));
        }

        public void UnregisterPool<T>() where T : PoolableObject
        {
            pools[typeof(T)].Clear();
            pools.Remove(typeof(T));
        }

        //public T GetItem<T>() where T : Component
        //{
        //    return pools[typeof(T)].GetHashCode();
        //}

        public override void Dispose()
        {
            Application.quitting -= Dispose;
            foreach (var pool in pools.Values)
            {
                pool.Clear();
            }
            pools.Clear();
        }
    }

}
