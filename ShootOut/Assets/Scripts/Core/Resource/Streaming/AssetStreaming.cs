using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace ShootOut.Core.Resources
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class AssetStreaming : MonoBehaviour
    {
        [SerializeField] private MeshFilter filter;
        [SerializeField] private Mesh low;
        [SerializeField] private Bounds bounds;
        [SerializeField] private TextAsset config;
        [SerializeField] private string groupName;
        [SerializeField] private string meshKey;

        private ResourceGroupLease lease;
        private CancellationTokenSource request;
        private float lowSince = -1f;
        private float retryAfter;
        private bool showHigh;

        // 베이킹 시점에만 설정한다. High 메시 자체는 직렬화하지 않는다.
        public void SetSource(MeshFilter target, Mesh original, Bounds area, TextAsset catalog, string group, string key)
        {
            filter = target;
            low = original;
            bounds = area;
            config = catalog;
            groupName = group;
            meshKey = key;
            filter.sharedMesh = low;
        }

        public bool GetIsLoaded()
        {
            return lease != null;
        }

        internal void Evaluate(StreamingView current, StreamingView future, bool hasPreview, float now)
        {
            float height = current.GetScreenHeight(bounds);
            bool preload = hasPreview && future.GetScreenHeight(bounds) >= StreamingView.HighThreshold;
            if (height >= StreamingView.HighThreshold)
            {
                showHigh = true;
            }
            if (height <= StreamingView.LowThreshold)
            {
                if (lowSince < 0f)
                {
                    lowSince = now;
                }
                if (now - lowSince >= StreamingView.ReleaseDelay)
                {
                    showHigh = false;
                }
            }
            else
            {
                lowSince = -1f;
            }

            if (!showHigh && !preload)
            {
                Restore();
                return;
            }
            if (lease != null)
            {
                apply();
            }
            else if (request == null && now >= retryAfter)
            {
                request = new CancellationTokenSource();
                _ = acquireAsync(request);
            }
        }

        private async Task acquireAsync(CancellationTokenSource owner)
        {
            ResourceGroupLease acquired = null;
            try
            {
                acquired = await ResourceManager.GetInstance().AcquireGroupAsync(config, groupName, owner.Token);
                if (owner != request || !isActiveAndEnabled)
                {
                    return;
                }
                lease = acquired;
                acquired = null;
                apply();
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception error)
            {
                if (owner == request)
                {
                    release();
                    retryAfter = Time.unscaledTime + 3f;
                    Debug.LogException(error, this);
                }
            }
            finally
            {
                acquired?.Dispose();
                if (request == owner)
                {
                    request = null;
                }
                owner.Dispose();
            }
        }

        private void apply()
        {
            Mesh mesh = showHigh ? lease.GetGroup().GetResource<Mesh>(meshKey) : low;
            if (filter.sharedMesh != mesh)
            {
                filter.sharedMesh = mesh;
            }
        }

        private void release()
        {
            if (lease != null)
            {
                if (filter != null)
                {
                    filter.sharedMesh = low;
                }
                lease.Dispose();
                lease = null;
            }
        }

        internal void Restore()
        {
            showHigh = false;
            var pending = request;
            request = null;
            pending?.Cancel();
            release();
        }

        private void OnDisable()
        {
            Restore();
            lowSince = -1f;
            retryAfter = 0f;
        }
    }
}
