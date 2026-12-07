using UnityEngine;
using UnityEngine.Pool;


public partial class PoolManager : Singleton<PoolManager>
{ 
    private sealed class GameObjectPool
    {
        private GameObject gameObject;
        private ObjectPool<GameObject> pool;

        public GameObjectPool(GameObject gameObject)
        {
            this.gameObject = gameObject;
        }
    }
    
}
