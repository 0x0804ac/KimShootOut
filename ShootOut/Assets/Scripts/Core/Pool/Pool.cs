using UnityEngine;
using UnityEngine.Pool;


namespace ShootOut.Core.Pool
{
    public partial class PoolManager : CoreSystem<PoolManager>
    {
        private abstract class IPool
        {
            public abstract void Clear();
        }

        private sealed class Pool<T> : IPool where T : PoolableObject
        {
            private T prefab;
            private IObjectPool<T> pool;

            public Pool(T prefab)
            {
                this.prefab = prefab;
                pool = new ObjectPool<T>(
                    createGameObject
                    );
            }

            private T createGameObject()
            {
                T target = Object.Instantiate<T>(prefab);
                target.SetPool(pool);

                return target;
            }

            public override void Clear()
            {
                pool.Clear();
            }
        }

    }
}

