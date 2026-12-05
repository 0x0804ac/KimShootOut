using UnityEngine;

public class GameBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void initialize()
    {
        Debug.Log("Called GameBootstrap.Initialize()");

        
    }
}
