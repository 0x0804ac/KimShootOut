using System;
using System.Threading;
using System.Threading.Tasks;
using ShootOut.Core.Resources;
using UnityEngine;

public sealed class GameManager : MonoBehaviour
{
    [SerializeField] private TextAsset sceneCatalog;
    [SerializeField] private string sceneGroup;
    [SerializeField] private GameSystem[] systems = Array.Empty<GameSystem>();

    private ResourceGroupLease resources;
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
            if (sceneCatalog != null)
            {
                var manager = ResourceManager.GetInstance();
                resources = await manager.AcquireGroupAsync(sceneCatalog, sceneGroup, cancellation);
                if (stopped || cancellation.IsCancellationRequested)
                {
                    resources.Dispose();
                    resources = null;
                    return;
                }
            }

            for (int i = 0; i < systems.Length; i++)
            {
                initializedSystems = i + 1;
                systems[i].Init(resources?.GetGroup());
            }
            running = true;
        }
        catch (Exception error)
        {
            if (!stopped && !cancellation.IsCancellationRequested)
            {
                Debug.LogException(error, this);
                Shutdown();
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
        Shutdown();
    }

    private void Shutdown()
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

        if (resources != null)
        {
            resources.Dispose();
            resources = null;
        }
    }
}
