using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ResourceMetadataTool;
using Object = UnityEngine.Object;

internal sealed class GroupEntry : IDisposable
{
    private readonly Dictionary<ResourceAssetReference, ResourceLease<Object>> leases = new();
    private readonly TaskCompletionSource<bool> completion = new();
    private bool released;

    internal Task GetReady()
    {
        return completion.Task;
    }

    internal void Start(IEnumerable<(Resource row, Type type)> members,
        Func<Resource, Type, Task<ResourceLease<Object>>> acquire, Action failed)
    {
        _ = loadAsync(members, acquire, failed);
    }

    private async Task loadAsync(IEnumerable<(Resource row, Type type)> members,
        Func<Resource, Type, Task<ResourceLease<Object>>> acquire, Action failed)
    {
        try
        {
            foreach (var member in members)
            {
                if (released)
                {
                    return;
                }
                var lease = await acquire(member.row, member.type);
                if (released)
                {
                    lease.Dispose();
                    return;
                }
                leases.Add(member.row.resource, lease);
            }
            completion.TrySetResult(true);
        }
        catch (Exception error)
        {
            failed();
            releaseLeases();
            completion.TrySetException(error);
        }
    }

    internal bool TryGet(ResourceAssetReference id, out Object value)
    {
        value = null;
        if (GetReady().Status != TaskStatus.RanToCompletion || !leases.TryGetValue(id, out var lease))
        {
            return false;
        }
        value = lease.GetValue();
        return true;
    }

    public void Dispose()
    {
        released = true;
        releaseLeases();
        completion.TrySetCanceled();
    }

    private void releaseLeases()
    {
        foreach (var lease in leases.Values)
        {
            lease.Dispose();
        }
        leases.Clear();
    }
}
