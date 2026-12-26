using UnityEngine;

internal sealed class ShotSlowMotion
{
    private const float MaxDuration = 3.5f;
    private const float RecoveryDuration = 0.12f;

    private Rigidbody ball;
    private RigidbodyInterpolation originalInterpolation;
    private float originalScale;
    private float originalStep;
    private float slowFactor;
    private float elapsed;
    private float recovery;
    private bool active;

    internal void Begin(Rigidbody target, float factor)
    {
        Restore();
        if (Time.timeScale <= 0f)
        {
            return;
        }

        ball = target;
        originalInterpolation = ball.interpolation;
        originalScale = Time.timeScale;
        originalStep = Time.fixedDeltaTime;
        elapsed = 0f;
        recovery = 0f;
        slowFactor = factor;
        active = true;
        ball.interpolation = RigidbodyInterpolation.Interpolate;
        SetSpeed(slowFactor);
    }

    internal void Tick(float deltaTime)
    {
        if (!active || Time.timeScale == 0f)
        {
            return;
        }

        elapsed += deltaTime;
        if (elapsed >= MaxDuration - RecoveryDuration)
        {
            recovery += deltaTime;
            if (recovery >= RecoveryDuration)
            {
                Restore();
                return;
            }
            SetSpeed(Mathf.SmoothStep(slowFactor, 1f, recovery / RecoveryDuration));
        }
    }

    private void SetSpeed(float factor)
    {
        Time.timeScale = originalScale * factor;
        Time.fixedDeltaTime = originalStep * factor;
    }

    internal void Restore()
    {
        if (!active)
        {
            return;
        }

        active = false;
        // A paused match stays paused, even if the camera is disabled.
        if (Time.timeScale > 0f)
        {
            Time.timeScale = originalScale;
        }
        Time.fixedDeltaTime = originalStep;
        if (ball != null)
        {
            ball.interpolation = originalInterpolation;
        }
        ball = null;
    }
}
