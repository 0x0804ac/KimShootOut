using UnityEngine;

namespace ShootOut.Core.Resources
{
    // 현재 시야와 다음 연출 시야에 같은 판정을 사용한다. 배치마다 배열을 할당하지 않는다.
    public readonly struct StreamingView
    {
        public const float HighThreshold = 0.30f;
        public const float LowThreshold = 0.18f;
        public const float ReleaseDelay = 0.75f;

        private readonly Vector3 eye;
        private readonly Quaternion inverse;
        private readonly float halfHeight;
        private readonly float halfWidth;
        private readonly float near;
        private readonly float far;

        public StreamingView(Camera camera, Pose pose, float fieldOfView)
        {
            eye = pose.position;
            inverse = Quaternion.Inverse(pose.rotation);
            halfHeight = Mathf.Tan(fieldOfView * Mathf.Deg2Rad * 0.5f);
            halfWidth = camera.aspect * halfHeight;
            near = camera.nearClipPlane;
            far = camera.farClipPlane;
        }

        public float GetScreenHeight(Bounds bounds)
        {
            Vector3 min = bounds.min;
            Vector3 max = bounds.max;
            float bottom = 1f;
            float top = -1f;
            int outside = 63;
            bool clipped = false;
            for (int i = 0; i < 8; i++)
            {
                var point = new Vector3((i & 1) == 0 ? min.x : max.x,
                    (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z);
                Vector3 p = inverse * (point - eye);
                float x = p.z * halfWidth;
                float y = p.z * halfHeight;
                // 여덟 점이 같은 평면 바깥에 있으면 시야 밖이다.
                outside &= (p.x < -x ? 1 : 0) | (p.x > x ? 2 : 0)
                    | (p.y < -y ? 4 : 0) | (p.y > y ? 8 : 0)
                    | (p.z < near ? 16 : 0) | (p.z > far ? 32 : 0);
                if (p.z < near)
                {
                    clipped = true;
                    continue;
                }
                float height = p.y / y;
                bottom = Mathf.Min(bottom, height);
                top = Mathf.Max(top, height);
            }
            if (outside != 0)
            {
                return 0f;
            }
            if (clipped)
            {
                return 1f;
            }
            return Mathf.Clamp01((Mathf.Min(1f, top) - Mathf.Max(-1f, bottom)) * 0.5f);
        }
    }
}
