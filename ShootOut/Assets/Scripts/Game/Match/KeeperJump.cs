using UnityEngine;

// The root follows the jump in the plane of the goal. The existing child box follows the pose.
internal sealed class KeeperJump
{
    private const float MaxDistanceInGoalWidths = 0.23f;
    private const float Clearance = 0.03f;
    private BoxCollider box;
    private Vector3 standingSize;
    private Vector3 standingCenter;
    private Vector3 blockingSize;
    private Vector3 blockingCenter;
    private Vector3 start;
    private Vector3 delta;

    internal void Prepare(PlayerController keeper)
    {
        start = keeper.transform.position;
        box = keeper.GetComponentInChildren<BoxCollider>();
        standingSize = box.size;
        standingCenter = box.center;
    }

    internal float GetFrontDepth()
    {
        return (standingCenter.z + standingSize.z * 0.5f) * box.transform.lossyScale.z;
    }

    internal void Begin(Stadium stadium, PlayerController keeper, Vector3 target, Vector3 contact, float power)
    {
        Vector3 right = keeper.transform.right;
        Vector3 offset = Vector3.ProjectOnPlane(target - start, stadium.GetIntoField());
        Vector3 direction = offset.normalized;
        float lateral = Vector3.Dot(offset, right);
        bool dive = Mathf.Abs(lateral) > 0.8f;
        float width = stadium.GetGoalWidth();
        float ground = stadium.GetGoalPoint(Vector2.zero).y;
        float top = ground + stadium.GetGoalHeight();
        float side = Vector3.Dot(start - stadium.GetKeeperSpot(), right);
        float strength = Mathf.Clamp01(power);

        // Even at full stretch the keeper cannot cover half a goal from the wrong side.
        blockingSize = standingSize;
        blockingCenter = standingCenter;
        if (strength > 0f)
        {
            blockingSize.x = dive ? 1.34f : standingSize.x;
            blockingSize.y = dive ? 1.28f : 1.88f;
            blockingCenter = new Vector3(dive ? Mathf.Sign(lateral) * 0.14f : 0f, 0f, standingCenter.z);
        }

        // Shorten the distance along the ray before scaling by power. Never turn the jump at a post.
        float distance = Mathf.Min(offset.magnitude, width * MaxDistanceInGoalWidths);
        float dx = Vector3.Dot(direction, right);
        float sideLimit = width * 0.5f - blockingSize.x * 0.5f - Clearance;
        if (Mathf.Abs(dx) > 0.0001f)
        {
            float remaining = sideLimit - Mathf.Sign(dx) * (side + blockingCenter.x);
            distance = Mathf.Min(distance, Mathf.Max(0f, remaining) / Mathf.Abs(dx));
        }
        if (Mathf.Abs(direction.y) > 0.0001f)
        {
            float remaining = direction.y > 0f ? top - start.y : start.y - ground;
            remaining -= blockingSize.y * 0.5f + Clearance;
            distance = Mathf.Min(distance, Mathf.Max(0f, remaining) / Mathf.Abs(direction.y));
        }
        delta = direction * (distance * strength);
        // A keeper already standing near a post can only extend the box into the goal.
        float endSide = side + Vector3.Dot(delta, right);
        blockingCenter.x = Mathf.Clamp(endSide + blockingCenter.x, -sideLimit, sideLimit) - endSide;
        if (strength > 0f)
        {
            Vector3 reach = start + delta + stadium.GetIntoField() * GetFrontDepth();
            Vector3 hands = reach + Vector3.ClampMagnitude(contact - reach, 0.85f);
            keeper.GetView()?.BeginSave(lateral, target.y - ground, dive, hands, Mathf.Max(0f, -delta.y));
        }
    }

    internal void SetProgress(PlayerController keeper, float progress)
    {
        float t = Mathf.SmoothStep(0f, 1f, progress);
        keeper.transform.position = start + delta * t;
        box.size = Vector3.Lerp(standingSize, blockingSize, t);
        box.center = Vector3.Lerp(standingCenter, blockingCenter, t);
        keeper.GetView()?.SetSaveProgress(progress);
    }

    internal bool GetContact(SphereCollider sphere, Vector3 position)
    {
        // Both objects are kinematic until contact. Query their current poses even between FixedUpdates.
        return box.enabled && Physics.ComputePenetration(sphere, position, sphere.transform.rotation,
            box, box.transform.position, box.transform.rotation, out _, out _);
    }

    internal void Reset()
    {
        if (box != null)
        {
            box.size = standingSize;
            box.center = standingCenter;
            box = null;
        }
    }
}
