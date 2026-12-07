using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public sealed class GameManager : MonoBehaviour
{
    [SerializeField] private TextAsset sceneCatalog;
    [SerializeField] private GameSystem[] systems = Array.Empty<GameSystem>();

    private readonly GameBootstrap bootstrap = new GameBootstrap();
    private int initializedSystems;
    private bool running;
    private bool stopped;

    private void Start()
    {
        _ = Init(destroyCancellationToken);
    }

    private async Task Init(CancellationToken cancellation)
    {
        try
        {
            ResourceManager resources = ResourceManager.GetInstance();
            await bootstrap.Init(resources, sceneCatalog, cancellation);
            cancellation.ThrowIfCancellationRequested();

            for (int i = 0; i < systems.Length; i++)
            {
                initializedSystems = i + 1;
                systems[i].Init(resources);
            }
            running = true;
        }
        catch (Exception error)
        {
            if (!stopped && !cancellation.IsCancellationRequested)
            {
                Debug.LogException(error, this);
                await ShutdownAsync();
            }
        }
    }

    private void Update()
    {
        if (running)
        {
            for (int i = 0; i < systems.Length; i++)
            {
                systems[i].Tick();
            }
        }
    }

    private void FixedUpdate()
    {
        if (running)
        {
            for (int i = 0; i < systems.Length; i++)
            {
                systems[i].FixedTick();
            }
        }
    }

    private void OnDestroy()
    {
        _ = ShutdownAsync();
    }

    private async Task ShutdownAsync()
    {
        stopped = true;
        running = false;
        while (initializedSystems > 0)
        {
            GameSystem system = systems[--initializedSystems];
            if (system != null)
            {
                try
                {
                    system.Shutdown();
                }
                catch (Exception error)
                {
                    Debug.LogException(error, this);
                }
            }
        }

        try
        {
            await bootstrap.ShutdownAsync();
        }
        catch (Exception error)
        {
            Debug.LogException(error, this);
        }
    }
}
