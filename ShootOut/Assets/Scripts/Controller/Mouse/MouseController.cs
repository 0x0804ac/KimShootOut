using UnityEngine;
using PointerActions = UserInputs.PointerActions;

public sealed class MouseController
{
    private PointerActions pointerActions;


    private readonly GoalScreenProjection projection;

    private readonly RectTransform aimImage;
    
    private Vector2 normalizedAim;
    private Vector2 lastMousePosition;
    private Rect lastInputBounds;

    public MouseController(
        Camera gameCamera, 
        BoxCollider goal, 
        RectTransform aimImage
        )
    {
        projection = new GoalScreenProjection(gameCamera, goal);
        this.aimImage = aimImage;
        Init();
    }

    public void Init()
    {
        projection.Init();
        ResetAimToCenter();
    }

    internal void SetAimPosition(Vector2 mousePosition)
    {
        if (!projection.TryGetBounds(out GoalScreenBounds bounds) || IsRepeatedInput(mousePosition, bounds))
        {
            return;
        }

        SelectPoint(bounds, bounds.GetClampedPoint(mousePosition));
        RememberInput(mousePosition, bounds);
    }

    internal bool TryGetShotTarget(out Vector3 target)
    {
        return projection.TryGetShotTarget(normalizedAim, out target);
    }

    private void ResetAimToCenter()
    {
        lastInputBounds = default;
        normalizedAim = new Vector2(0.5f, 0.5f);
        if (projection.TryGetBounds(out GoalScreenBounds bounds))
        {
            SelectPoint(bounds, bounds.GetCenter());
        }
    }

    private void SelectPoint(in GoalScreenBounds bounds, Vector2 screenPoint)
    {
        // Store the selection relative to the goal so it survives a viewport resize.
        normalizedAim = bounds.GetNormalizedPoint(screenPoint);
        MovePointer(screenPoint);
    }

    private void MovePointer(Vector2 screenPoint)
    {
        if (!aimImage.position.Equals((Vector3)screenPoint))
        {
            aimImage.position = screenPoint;
        }
    }

    private bool IsRepeatedInput(Vector2 mousePosition, in GoalScreenBounds bounds)
    {
        return lastMousePosition.Equals(mousePosition) && lastInputBounds == bounds.GetEnclosingRect();
    }

    private void RememberInput(Vector2 mousePosition, in GoalScreenBounds bounds)
    {
        lastMousePosition = mousePosition;
        lastInputBounds = bounds.GetEnclosingRect();
    }
}
