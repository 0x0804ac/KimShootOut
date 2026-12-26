using UnityEngine;

internal readonly struct GoalScreenBounds
{
    private readonly Vector2 bottomLeft;
    private readonly Vector2 bottomRight;
    private readonly Vector2 topRight;
    private readonly Vector2 topLeft;
    private readonly Rect enclosingRect;
    private readonly float orientation;

    internal GoalScreenBounds(Vector2 bottomLeft, Vector2 bottomRight, Vector2 topRight, Vector2 topLeft)
    {
        this.bottomLeft = bottomLeft;
        this.bottomRight = bottomRight;
        this.topRight = topRight;
        this.topLeft = topLeft;
        orientation = GetSideOfLine(bottomLeft, bottomRight, topLeft);

        Vector2 min = Vector2.Min(Vector2.Min(bottomLeft, bottomRight), Vector2.Min(topLeft, topRight));
        Vector2 max = Vector2.Max(Vector2.Max(bottomLeft, bottomRight), Vector2.Max(topLeft, topRight));
        enclosingRect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    internal bool GetIsValid()
    {
        return Mathf.Abs(orientation) > Mathf.Epsilon;
    }

    internal Rect GetEnclosingRect()
    {
        return enclosingRect;
    }

    internal Vector2 GetNormalizedPoint(Vector2 screenPoint)
    {
        return Rect.PointToNormalized(enclosingRect, screenPoint);
    }

    internal Vector2 GetScreenPoint(Vector2 normalizedPoint)
    {
        return Rect.NormalizedToPoint(enclosingRect, normalizedPoint);
    }

    internal Vector2 GetCenter()
    {
        return (bottomLeft + bottomRight + topRight + topLeft) * 0.25f;
    }

    internal Vector2 GetClampedPoint(Vector2 point)
    {
        if (Contains(point))
        {
            return point;
        }
        return GetClosestBoundaryPoint(point);
    }

    private bool Contains(Vector2 point)
    {
        return IsInsideEdge(point, bottomLeft, bottomRight) &&
               IsInsideEdge(point, bottomRight, topRight) &&
               IsInsideEdge(point, topRight, topLeft) &&
               IsInsideEdge(point, topLeft, bottomLeft);
    }

    private bool IsInsideEdge(Vector2 point, Vector2 start, Vector2 end)
    {
        return orientation * GetSideOfLine(start, end, point) >= 0f;
    }

    private static float GetSideOfLine(Vector2 start, Vector2 end, Vector2 point)
    {
        return Vector2.Dot(Vector2.Perpendicular(end - start), point - start);
    }

    private Vector2 GetClosestBoundaryPoint(Vector2 point)
    {
        Vector2 bottom = GetClosestPointOnSegment(point, bottomLeft, bottomRight);
        Vector2 right = GetClosestPointOnSegment(point, bottomRight, topRight);
        Vector2 top = GetClosestPointOnSegment(point, topRight, topLeft);
        Vector2 left = GetClosestPointOnSegment(point, topLeft, bottomLeft);
        Vector2 closestHorizontal = GetCloserPoint(point, bottom, top);
        Vector2 closestVertical = GetCloserPoint(point, left, right);
        return GetCloserPoint(point, closestHorizontal, closestVertical);
    }

    private static Vector2 GetClosestPointOnSegment(Vector2 point, Vector2 start, Vector2 end)
    {
        Vector2 edge = end - start;
        float lengthSquared = edge.sqrMagnitude;
        if (lengthSquared == 0f)
        {
            return start;
        }
        float fraction = Vector2.Dot(point - start, edge) / lengthSquared;
        return start + edge * Mathf.Clamp01(fraction);
    }

    private static Vector2 GetCloserPoint(Vector2 point, Vector2 first, Vector2 second)
    {
        return (point - first).sqrMagnitude <= (point - second).sqrMagnitude ? first : second;
    }
}
