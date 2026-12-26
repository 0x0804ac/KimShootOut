using UnityEngine;

internal enum SaveResult
{
    Moving,
    Rebound,
    Miss,
    Clash
}

// Predict the interception before choosing a motion, then sample the same arc through contact.
internal sealed class SaveAttempt
{
    private const float ChargeTravel = 0.55f;
    private const float JumpDuration = 0.42f;
    private readonly KeeperFootwork footwork = new KeeperFootwork();
    private readonly KeeperJump jump = new KeeperJump();
    private bool central;
    private Stadium stadium;
    private Rigidbody ball;
    private SphereCollider sphere;
    private Vector3 start;
    private Quaternion rotation;
    private Vector3 velocity;
    private Vector3 spin;
    private float contactTime;
    private float handDepth;
    private float lineTime;
    private float sampleTime;
    private float step;
    private Vector3 intoField;
    private double startTime;

    internal void BeginApproach(Stadium field, PlayerController keeper)
    {
        stadium = field;
        jump.Prepare(keeper);
        ball = stadium.GetBallRigidbody();
        sphere = ball.GetComponent<SphereCollider>();
        start = ball.position;
        rotation = ball.rotation;
        velocity = ball.linearVelocity;
        spin = ball.angularVelocity;
        intoField = stadium.GetIntoField();
        float speed = Mathf.Max(0.01f, -Vector3.Dot(velocity, intoField));
        float distance = Vector3.Dot(start - keeper.transform.position, intoField);
        handDepth = jump.GetFrontDepth() + stadium.GetBallRadius() - 0.002f;
        contactTime = Mathf.Max(0f, distance - handDepth) / speed;
        lineTime = Vector3.Dot(start - stadium.GetGoalPoint(Vector2.zero), intoField) / speed;
        step = stadium.GetBallRadius() * 0.4f / Mathf.Max(velocity.magnitude, 1f);
        // Prefer the normal interception plane. A high or angled shot can enter the box
        // slightly before or after it. Decide once, before playing any jump animation.
        central = TryFindClash(contactTime, lineTime, out float time) ||
            TryFindClash(contactTime, 0f, out time);
        if (central)
        {
            contactTime = time;
        }
        ball.isKinematic = true;
    }

    private bool TryFindClash(float from, float to, out float time)
    {
        int count = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(to - from) / step));
        for (int i = 0; i <= count; i++)
        {
            time = Mathf.Lerp(from, to, (float)i / count);
            if (stadium.GetInsideClashZone(GetBallPoint(time)))
            {
                return true;
            }
        }
        time = 0f;
        return false;
    }

    internal bool GetCentral()
    {
        return central;
    }

    internal void SetChargeProgress(float progress)
    {
        MoveBall(contactTime * ChargeTravel * Mathf.Clamp01(progress));
    }

    private Vector3 GetBallPoint(float time)
    {
        return start + velocity * time + Physics.gravity * (0.5f * time * time);
    }

    private void MoveBall(float time)
    {
        sampleTime = time;
        Vector3 position = GetBallPoint(time);
        Quaternion orientation = rotation;
        if (spin.sqrMagnitude > 0f)
        {
            orientation = Quaternion.AngleAxis(spin.magnitude * time * Mathf.Rad2Deg, spin) * rotation;
        }
        ball.position = position;
        ball.rotation = orientation;
        ball.transform.SetPositionAndRotation(position, orientation);
    }

    internal void Begin(PlayerController keeper, Vector3 shotTarget, float power)
    {
        startTime = Time.timeAsDouble;
        Vector3 contact = GetBallPoint(contactTime);
        if (central)
        {
            footwork.Begin(keeper, stadium, contact, handDepth, power);
        }
        else
        {
            jump.Begin(stadium, keeper, shotTarget, contact, power);
        }
    }

    internal SaveResult Tick(PlayerController keeper)
    {
        float elapsed = (float)(Time.timeAsDouble - startTime);
        if (central)
        {
            float progress = Mathf.Clamp01(elapsed / footwork.GetDuration());
            footwork.Tick(keeper, elapsed);
            MoveBall(contactTime * Mathf.Lerp(ChargeTravel, 1f, progress));
            return progress >= 1f ? SaveResult.Clash : SaveResult.Moving;
        }

        if (sampleTime < contactTime)
        {
            float t = Mathf.Clamp01(elapsed / JumpDuration);
            jump.SetProgress(keeper, t);
            MoveBall(contactTime * Mathf.Lerp(ChargeTravel, 1f, t));
            if (t < 1f)
            {
                return SaveResult.Moving;
            }
        }

        // Sweep the rest of the box in sub-radius steps so a fast grazing shot cannot tunnel.
        float until = Mathf.Min(lineTime, contactTime + Mathf.Max(0f, elapsed - JumpDuration));
        while (true)
        {
            if (jump.GetContact(sphere, ball.position))
            {
                Rebound();
                return SaveResult.Rebound;
            }
            if (sampleTime >= lineTime)
            {
                Release(velocity + Physics.gravity * sampleTime);
                return SaveResult.Miss;
            }
            if (sampleTime >= until)
            {
                return SaveResult.Moving;
            }
            MoveBall(Mathf.Min(until, sampleTime + step));
        }
    }

    internal void Rebound()
    {
        Vector3 incoming = velocity + Physics.gravity * sampleTime;
        Vector3 rebound = Vector3.Reflect(incoming, intoField) * 0.36f;
        rebound.y = Mathf.Max(rebound.y, 1.6f);
        Release(rebound);
    }

    private void Release(Vector3 speed)
    {
        ball.isKinematic = false;
        ball.angularVelocity = spin;
        ball.linearVelocity = speed;
    }

    internal void Reset()
    {
        central = false;
        jump.Reset();
        sphere = null;
        ball = null;
        stadium = null;
    }
}
