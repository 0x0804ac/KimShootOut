using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShootOut.Core.Pool
{
    public sealed class PoolConfig : ScriptableObject
    {
        [Serializable]
        public struct PoolEntry
        {
            public string key;
            public GameObject prefab;
            public int defaultCapacity;
        }

        [SerializeField] private List<PoolEntry> entries = new();

        public List<PoolEntry> GetEntries()
        {
            return entries;
        }
    }
}
