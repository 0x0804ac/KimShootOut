using UnityEngine;

namespace ShootOut.Core.Resources
{
    // 베이커가 경기 카메라에 한 개만 생성한다. 지역 씬 없이 상주하는 배치도 처리한다.
    [DefaultExecutionOrder(1000)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class WorldStreaming : MonoBehaviour
    {
        [SerializeField] private AssetStreaming[] assets = System.Array.Empty<AssetStreaming>();

        private Camera observer;
        private Pose preview;
        private float previewFov;
        private bool hasPreview;
        private float nextUpdate;
        private Vector3 lastPosition;
        private Quaternion lastRotation;
        private float lastFov;

        public void SetAssets(AssetStreaming[] value)
        {
            assets = value;
        }

        public void SetPreview(Pose pose, float fieldOfView)
        {
            preview = pose;
            previewFov = fieldOfView;
            hasPreview = true;
            nextUpdate = 0f;
        }

        public void ClearPreview()
        {
            hasPreview = false;
            nextUpdate = 0f;
        }

        private void OnEnable()
        {
            observer = GetComponent<Camera>();
            nextUpdate = 0f;
        }

        private void LateUpdate()
        {
            float now = Time.unscaledTime;
            transform.GetPositionAndRotation(out Vector3 position, out Quaternion rotation);
            float fov = observer.fieldOfView;
            if (now < nextUpdate && (position - lastPosition).sqrMagnitude < 4f
                && Mathf.Abs(Quaternion.Dot(rotation, lastRotation)) > 0.996f && Mathf.Abs(fov - lastFov) < 5f)
            {
                return;
            }

            lastPosition = position;
            lastRotation = rotation;
            lastFov = fov;
            nextUpdate = now + 0.1f;
            var current = new StreamingView(observer, new Pose(position, rotation), fov);
            var future = hasPreview ? new StreamingView(observer, preview, previewFov) : default;
            foreach (var asset in assets)
            {
                if (asset != null && asset.isActiveAndEnabled)
                {
                    if (observer.enabled)
                    {
                        asset.Evaluate(current, future, hasPreview, now);
                    }
                    else
                    {
                        asset.Restore();
                    }
                }
            }
        }

        private void OnDisable()
        {
            ClearPreview();
            foreach (var asset in assets)
            {
                if (asset != null)
                {
                    asset.Restore();
                }
            }
        }
    }
}
