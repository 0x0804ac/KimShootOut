using System;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Object = UnityEngine.Object;

namespace ShootOut.Core.Resources
{
    public sealed class ResourceLease<T> : IDisposable where T : Object
    {
        private T asset;
        private AsyncOperationHandle handle;
        private Action<IDisposable> onRelease;

        internal ResourceLease(T asset, AsyncOperationHandle handle, Action<IDisposable> onRelease)
        {
            this.asset = asset;
            this.handle = handle;
            this.onRelease = onRelease;
        }

        public T GetValue()
        {
            if (onRelease == null)
            {
                throw new ObjectDisposedException(nameof(ResourceLease<T>));
            }
            return asset;
        }

        public void Dispose()
        {
            if (onRelease == null)
            {
                return;
            }

            onRelease(this);
            onRelease = null;
            asset = null;
            if (handle.IsValid())
            {
                Addressables.Release(handle);
            }
            handle = default;
        }
    }
}
