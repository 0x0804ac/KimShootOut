using ShootOut.Core.Input;
using ShootOut.Core.Pool;
using UnityEngine;
using ResourceManager = ShootOut.Core.Resources.ResourceManager;

namespace ShootOut.Core.Bootstrap
{
    public static class CoreBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void InitializeCoreSystems()
        {
            Application.quitting += InputManager.GetInstance().Dispose;
            Application.quitting += ResourceManager.GetInstance().Dispose;
            UnityEngine.SceneManagement.SceneManager.sceneUnloaded += ResourceManager.GetInstance().ClearCatalogs;
            Application.quitting += PoolManager.GetInstance().Dispose;
        }
    }
}
