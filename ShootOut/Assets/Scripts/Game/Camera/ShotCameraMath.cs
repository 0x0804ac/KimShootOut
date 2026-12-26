using UnityEngine;

internal static class ShotCameraMath
{
    // Measured screen-height ratio of X Bot's crouched keeper and upright kicker at equal depth.
    private const float KeeperStanceScale = 0.9f;

    internal static Pose GetDefenderPose(Pose aim, Stadium stadium)
    {
        // Use the starting marks, independent of movement before the shot.
        Vector3 kicker = stadium.GetKickerSpot();
        Vector3 keeper = stadium.GetKeeperSpot();
        float ground = stadium.GetGoalPoint(new Vector2(0.5f, 0f)).y;
        kicker.y = ground;
        keeper.y = ground;
        Quaternion turn = Quaternion.AngleAxis(180f, Vector3.up);
        Vector3 offset = turn * (aim.position - kicker) * KeeperStanceScale;
        return new Pose(keeper + offset, turn * aim.rotation);
    }

    internal static Vector3 GetDefenderAnchor(Vector3 anchor, Vector3 goal, float goalWidth, Vector3 forward,
        Vector3 keeper, Vector3 ball)
    {
        Vector3 across = Vector3.Cross(Vector3.up, forward);
        float shoulder = Vector3.Dot(anchor - goal, across);
        float keeperOffset = Vector3.Dot(keeper - goal, across);
        float ballOffset = Vector3.Dot(ball - goal, across);
        float offset = shoulder;

        // For a keeper already near a post, frame their back from the inside.
        // When moving into a wide shot, leave room for the full dive on that half of the goal.
        if (Mathf.Abs(ballOffset - keeperOffset) > goalWidth * 0.36f)
        {
            offset = Mathf.Lerp(keeperOffset, ballOffset, 0.5f);
        }
        else if (Mathf.Abs(keeperOffset) > Mathf.Abs(shoulder))
        {
            offset = Mathf.Sign(keeperOffset) * Mathf.Max(goalWidth * 0.25f, Mathf.Abs(keeperOffset) - Mathf.Abs(shoulder));
        }
        else if (keeperOffset * ballOffset > 0f && Mathf.Abs(ballOffset) > Mathf.Abs(shoulder) * 0.5f)
        {
            offset = Mathf.Sign(ballOffset) * goalWidth * 0.25f;
        }
        else
        {
            float side = Mathf.Abs(keeperOffset) > 0.1f ? keeperOffset : ballOffset;
            if (side * shoulder < 0f)
            {
                offset = -shoulder;
            }
        }
        return anchor + across * (offset - shoulder);
    }

    internal static Vector3 GetZoomPosition(Vector3 start, Vector3 ball, float stopDistance)
    {
        Vector3 offset = start - ball;
        return ball + Vector3.ClampMagnitude(offset, stopDistance);
    }

    internal static float GetOrbitProgress(float depth, float elapsed)
    {
        float travel = Mathf.InverseLerp(0.5f, 0.75f, depth);
        return Mathf.Max(travel, Mathf.Clamp01(elapsed / 0.8f));
    }

    // Start on the actual shot heading, finish exactly opposite the initial attacker.
    internal static Vector3 GetOrbitDirection(Vector3 forward, float startAngle, float side, float progress)
    {
        float angle = Mathf.Lerp(startAngle, side * 180f, progress);
        return Quaternion.AngleAxis(angle, Vector3.up) * forward;
    }

    internal static float GetEase(float value)
    {
        return Mathf.SmoothStep(0f, 1f, value);
    }
}
