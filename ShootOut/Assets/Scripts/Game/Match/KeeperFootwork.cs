using UnityEngine;

// The central contest always starts with a planted block. Power changes the approach speed.
internal sealed class KeeperFootwork
{
    private const float JogDistance = 1.35f;
    private const float BlockDuration = 0.32f;
    private Vector3 start;
    private Vector3 stance;
    private Vector3 contact;
    private float height;
    private float moveTime;
    private bool blocking;

    internal void Begin(PlayerController keeper, Stadium stadium, Vector3 point, float handDepth, float power)
    {
        start = keeper.transform.position;
        contact = point;
        height = contact.y - stadium.GetGoalPoint(Vector2.zero).y;
        // Step under a high ball so both hands can reach it without leaving the ground.
        float reach = Mathf.Lerp(handDepth, 0.38f, Mathf.InverseLerp(1.75f, 2.05f, height));
        stance = contact - stadium.GetIntoField() * reach;
        stance.y = start.y;
        Vector3 travel = stance - start;
        float distance = travel.magnitude;
        blocking = false;
        if (distance < 0.10f)
        {
            // Within hand reach, keep both feet planted.
            stance = start;
            moveTime = 0f;
            return;
        }

        bool jog = distance >= JogDistance;
        float speed = jog ? Mathf.Lerp(3.4f, 5f, power) : Mathf.Lerp(1.7f, 2.6f, power);
        moveTime = Mathf.Max(0.20f, distance / speed);
        Vector3 local = keeper.transform.InverseTransformDirection(travel.normalized);
        keeper.GetView()?.BeginKeeperMove(local, jog);
    }

    internal float GetDuration()
    {
        return moveTime + BlockDuration;
    }

    internal void Tick(PlayerController keeper, float elapsed)
    {
        if (elapsed < moveTime)
        {
            float t = elapsed / moveTime;
            float progress = Mathf.Lerp(t, Mathf.SmoothStep(0f, 1f, t), 0.45f);
            keeper.transform.position = Vector3.Lerp(start, stance, progress);
            return;
        }

        PlayerView view = keeper.GetView();
        if (!blocking)
        {
            keeper.transform.position = stance;
            view?.SetMovement(Vector3.zero);
            view?.BeginSave(0f, height, false, contact, 0f, grounded: true);
            blocking = true;
        }
        view?.SetSaveProgress(Mathf.Clamp01((elapsed - moveTime) / BlockDuration));
    }
}
