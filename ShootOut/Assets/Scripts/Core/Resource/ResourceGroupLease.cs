using System;

namespace ShootOut.Core.Resources
{
    // 그룹을 공유해도 사용권은 요청자마다 하나씩 발급한다.
    public sealed class ResourceGroupLease : IDisposable
    {
        private ResourceGroup group;
        private readonly Action<ResourceGroup> release;

        internal ResourceGroupLease(ResourceGroup group, Action<ResourceGroup> release)
        {
            this.group = group;
            this.release = release;
        }

        public ResourceGroup GetGroup()
        {
            if (group == null || group.stop.IsCancellationRequested)
            {
                throw new ObjectDisposedException(nameof(ResourceGroupLease));
            }
            return group;
        }

        public void Dispose()
        {
            ResourceGroup owned = group;
            group = null;
            if (owned != null)
            {
                release(owned);
            }
        }
    }
}
