using UnityEngine;

namespace ShootOut.Preferences
{
    // 카메라의 흔들림 전용 자식 Transform에 배치한다. 메뉴와 플레이가 같은 감쇠 곡선을 사용한다.
    public sealed class PreferencesShake : MonoBehaviour
    {
        public const float DURATION = 0.45f;

        [SerializeField] private float unitsPerPixel = 0.01f;

        private float startTime;
        private float scale;
        private Vector3 origin;
        private bool playing;

        private void LateUpdate()
        {
            if (!playing)
            {
                return;
            }

            float elapsed = Time.unscaledTime - startTime;
            transform.localPosition = origin + (Vector3)(Sample(elapsed, scale) * unitsPerPixel);
            playing = elapsed < DURATION;
        }

        private void OnDisable()
        {
            if (playing)
            {
                transform.localPosition = origin;
                playing = false;
            }
        }

        public void Play(PreferencesService preferences)
        {
            if (!playing)
            {
                origin = transform.localPosition;
            }

            startTime = Time.unscaledTime;
            scale = preferences.GetScreenShakeScale();
            playing = true;
        }

        public static Vector2 Sample(float elapsed, float strength)
        {
            float amplitude = 12f * Mathf.Clamp01(strength) * Mathf.Clamp01(1f - elapsed / DURATION);
            return new Vector2(Mathf.Sin(elapsed * 95f), Mathf.Sin(elapsed * 73f)) * amplitude;
        }
    }
}
