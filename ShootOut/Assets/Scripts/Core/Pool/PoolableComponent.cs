using System;
using UnityEngine;
using UnityEngine.Pool;

namespace ShootOut.Core.Pool
{
    public class PoolableObject : Component
    {
        protected IObjectPool<PoolableObject> pool;

        public PoolableObject()
        {

        }

        public void SetPool<T>(IObjectPool<T> pool) where T : PoolableObject
        {
            this.pool = (IObjectPool<PoolableObject>)pool;
        }

        public void Dispose()
        {
            pool.Release(this);
        }
    }
}