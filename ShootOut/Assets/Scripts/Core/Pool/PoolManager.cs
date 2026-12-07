using UnityEngine;
using System.Collections.Generic;


public partial class PoolManager : Singleton<PoolManager>
{

    private Dictionary<PoolKey, GameObjectPool> pools;
    PoolManager()
    {

    }

}
