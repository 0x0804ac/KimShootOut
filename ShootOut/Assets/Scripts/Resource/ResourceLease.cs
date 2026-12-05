using System;
using Object = UnityEngine.Object;

public sealed class ResourceLease<T> : IDisposable where T : Object
{
    private Func<T> read;
    private Action release;

    internal ResourceLease(Func<T> read, Action release)
    {
        this.read = read;
        this.release = release;
    }

    public T GetValue()
    {
        return read != null ? read() : throw new ObjectDisposedException(nameof(ResourceLease<T>));
    }

    public void Dispose()
    {
        read = null;
        var action = release;
        release = null;
        action?.Invoke();
    }
}
