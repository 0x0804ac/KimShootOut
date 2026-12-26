using UnityEngine;

// Holds one shot while a save is selected, then plays the remaining approach in sync with the keeper.
internal sealed class SaveAttempt
{
    private const float ReachDuration = 0.42f;
    private Rigidbody ball;
    private Vector3 start;
    private Vector3 velocity;
    private Vector3 spin;
    private float contactTime;
    private Vector3 intoField;
    private Vector3 keeperStart;
    private Vector3 keeperEnd;
    private bool saved;
    private double startTime;
    private Collider ballCollider;
    private Collider keeperCollider;

    internal void Hold(Rigidbody body)
    {
        ball = body;
        start = ball.position;
        velocity = ball.linearVelocity;
        spin = ball.angularVelocity;
        ball.isKinematic = true;
        ball.position = start;
    }

    internal void Begin(Stadium stadium, PlayerController keeper, DefenderController defense,
        Vector3 shotTarget, float shotPower)
    {
        saved = defense.GetCanSave(shotTarget, shotPower);
        startTime = Time.timeAsDouble;
        intoField = stadium.GetIntoField();
        keeperStart = stadium.GetKeeperSpot();

        // The hands meet the ball just in front of the keeper. Preserve the original ballistic path.
        float distance = Vector3.Dot(start - keeperStart, intoField) - 0.65f;
        contactTime = Mathf.Max(0f, distance) / Mathf.Max(0.01f, -Vector3.Dot(velocity, intoField));
        Vector3 target = saved ? GetBallPoint(contactTime) : defense.GetTarget();
        target += intoField * (Vector3.Dot(keeperStart - target, intoField) + 0.65f);
        float lateral = Vector3.Dot(target - keeperStart, keeper.transform.right);
        float height = target.y - stadium.GetGoalPoint(Vector2.zero).y;
        bool dive = Mathf.Abs(lateral) > 0.8f;
        float reach = dive ? Mathf.Sign(lateral) * 0.65f : 0f;
        keeperEnd = keeperStart + keeper.transform.right * (lateral - reach);
        keeper.GetView()?.BeginSave(lateral, height, dive, target);

        // A weak or misplaced attempt must not become a save via the old full-body box.
        var sphere = ball.GetComponent<Collider>();
        var body = keeper.GetComponentInChildren<Collider>();
        if (sphere != null && body != null && !Physics.GetIgnoreCollision(sphere, body))
        {
            ballCollider = sphere;
            keeperCollider = body;
            Physics.IgnoreCollision(sphere, body, true);
        }
    }

    private Vector3 GetBallPoint(float time)
    {
        return start + velocity * time + Physics.gravity * (0.5f * time * time);
    }

    internal bool Tick(PlayerController keeper)
    {
        float t = Mathf.Clamp01((float)(Time.timeAsDouble - startTime) / ReachDuration);
        Vector3 point = GetBallPoint(contactTime * t);
        ball.position = point;
        keeper.transform.position = Vector3.Lerp(keeperStart, keeperEnd, Mathf.SmoothStep(0f, 1f, t));
        keeper.GetView()?.SetSaveProgress(t);
        if (t < 1f)
        {
            return false;
        }

        ball.isKinematic = false;
        ball.angularVelocity = spin;
        Vector3 incoming = velocity + Physics.gravity * contactTime;
        if (saved)
        {
            Vector3 rebound = Vector3.Reflect(incoming, intoField) * 0.36f;
            rebound.y = Mathf.Max(rebound.y, 1.6f);
            ball.linearVelocity = rebound;
        }
        else
        {
            ball.linearVelocity = incoming;
        }
        return true;
    }

    internal bool GetSaved()
    {
        return saved;
    }

    internal void Reset()
    {
        if (ballCollider != null && keeperCollider != null)
        {
            Physics.IgnoreCollision(ballCollider, keeperCollider, false);
        }
        ballCollider = null;
        keeperCollider = null;
        ball = null;
        saved = false;
    }
}
