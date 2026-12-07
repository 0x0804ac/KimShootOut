using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Utils
{
    public static class Scene
    {
        public struct SceneData
        {
            public string sceneName;
            public LoadSceneMode sceneMode;

            public SceneData(string sceneName, LoadSceneMode sceneMode = LoadSceneMode.Single)
            {
                this.sceneName = sceneName;
                this.sceneMode = sceneMode;
            }
        }

        public static void Load(SceneData data)
        {
            SceneManager.LoadSceneAsync(data.sceneName, data.sceneMode);
        }
    }
}