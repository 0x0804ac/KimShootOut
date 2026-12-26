using UnityEngine;

internal sealed class GoalScreenProjection
{
    private readonly Camera gameCamera;
    private readonly BoxCollider goal;
    private Rect cachedViewport;
    private GoalScreenBounds screenBounds;
    private Plane goalPlane;

    internal GoalScreenProjection(Camera gameCamera, BoxCollider goal)
    {
        this.gameCamera = gameCamera;
        this.goal = goal;
    }

    internal void Init()
    {
        RebuildProjection(gameCamera.pixelRect);
    }

    internal bool TryGetBounds(out GoalScreenBounds bounds)
    {
        Rect viewport = gameCamera.pixelRect;
        if (viewport != cachedViewport)
        {
            RebuildProjection(viewport);
        }
        bounds = screenBounds;
        return bounds.GetIsValid();
    }

    internal bool TryGetShotTarget(Vector2 normalizedAim, out Vector3 target)
    {
        if (TryGetBounds(out GoalScreenBounds bounds))
        {
            Vector2 screenPoint = bounds.GetScreenPoint(normalizedAim);
            return TryIntersectGoalPlane(screenPoint, out target);
        }
        target = default;
        return false;
    }

    private void RebuildProjection(Rect viewport)
    {
        cachedViewport = viewport;
        screenBounds = default;
        if (viewport.width > 0f && viewport.height > 0f)
        {
            ProjectGoal();
        }
    }

    private void ProjectGoal()
    {
        Transform frame = goal.transform;
        Vector3 center = frame.TransformPoint(goal.center);
        Vector3 halfWidth = frame.TransformVector(Vector3.forward * (goal.size.z * 0.5f));
        Vector3 halfHeight = frame.TransformVector(Vector3.up * (goal.size.y * 0.5f));

        goalPlane = new Plane(Vector3.Cross(halfWidth, halfHeight), center);
        screenBounds = ProjectCorners(center, halfWidth, halfHeight);
    }

    private GoalScreenBounds ProjectCorners(Vector3 center, Vector3 halfWidth, Vector3 halfHeight)
    {
        Vector3 bottomLeft = gameCamera.WorldToScreenPoint(center - halfWidth - halfHeight);
        Vector3 bottomRight = gameCamera.WorldToScreenPoint(center + halfWidth - halfHeight);
        Vector3 topRight = gameCamera.WorldToScreenPoint(center + halfWidth + halfHeight);
        Vector3 topLeft = gameCamera.WorldToScreenPoint(center - halfWidth + halfHeight);
        if (bottomLeft.z <= 0f || bottomRight.z <= 0f || topRight.z <= 0f || topLeft.z <= 0f)
        {
            return default;
        }
        return new GoalScreenBounds(bottomLeft, bottomRight, topRight, topLeft);
    }

    private bool TryIntersectGoalPlane(Vector2 screenPoint, out Vector3 target)
    {
        Ray ray = gameCamera.ScreenPointToRay(screenPoint);
        if (goalPlane.Raycast(ray, out float distance))
        {
            target = ray.GetPoint(distance);
            return true;
        }
        target = default;
        return false;
    }
}
