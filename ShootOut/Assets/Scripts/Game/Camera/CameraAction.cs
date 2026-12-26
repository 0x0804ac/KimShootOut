using System.Collections.Generic;
using ShootOut.Core.Resources;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class CameraAction : MonoBehaviour
{
    internal event System.Action DefenderReady;

    private enum Phase
    {
        Aim,
        Zoom,
        BallFollow,
        Orbit,
        Defender,
        Clash,
        Return
    }

    [SerializeField, Min(1f)] private float zoomStopDistance = 3.2f;
    [SerializeField, Range(10f, 60f)] private float zoomFieldOfView = 26f;
    [SerializeField, Range(40f, 100f)] private float followFieldOfView = 62f;
    [SerializeField] private Material goalNet;
    [SerializeField, Range(0.1f, 1f)] private float slowMotionScale = 0.2f;

    private const float FollowBlendDuration = 0.12f;
    private const float ReturnDuration = 0.35f;
    private const float SaveHoldDuration = 0.32f;
    private const float FollowHeight = 0.18f;
    private const float FollowDistance = 0.65f;

    private readonly ShotSlowMotion slowMotion = new ShotSlowMotion();
    private readonly List<MeshRenderer> goalPanels = new List<MeshRenderer>(4);
    private readonly List<Material> originalMaterials = new List<Material>(4);
    private Camera gameCamera;
    private WorldStreaming streaming;
    private Phase phase;
    private Pose aimPose;
    private float aimFov;
    private float aimNear;
    private Rigidbody ball;
    private Transform keeper;
    private Pose defenderPose;
    private float defenderFov;
    private float reachFov;
    private Vector3 forward;
    private Vector3 goalCenter;
    private float goalWidth;
    private Vector3 zoomPosition;
    private float runUpProgress;
    private Vector3 ballStart;
    private float goalDistance;
    private Vector3 heading;
    private int launchFrame;
    private float elapsed;
    private float orbitProgress;
    private float orbitStartAngle;
    private float orbitSide;
    private Pose returnPose;
    private float returnFov;
    private float returnDelay;
    private Pose clashFrom;
    private Vector3 clashFocus;
    private Vector3 clashOffset;
    private float clashFov;
    private float pressure;
    private float pulse;
    private bool knockback;

    private void Awake()
    {
        gameCamera = GetComponent<Camera>();
    }

    internal bool GetIsDefenderView()
    {
        return phase == Phase.Defender;
    }

    internal bool GetIsTrackingShot()
    {
        return phase == Phase.BallFollow || phase == Phase.Orbit;
    }

    internal void BeginRunUp(Stadium stadium, Transform attacker, Transform goalkeeper)
    {
        if (!isActiveAndEnabled || !gameCamera.enabled)
        {
            return;
        }

        ResetForTurn();
        aimPose = new Pose(transform.position, transform.rotation);
        aimFov = gameCamera.fieldOfView;
        aimNear = gameCamera.nearClipPlane;
        ball = stadium.GetBallRigidbody();
        keeper = goalkeeper;
        forward = Vector3.ProjectOnPlane(attacker.forward, Vector3.up).normalized;
        goalCenter = stadium.GetGoalPoint(new Vector2(0.5f, 0.5f));
        goalWidth = stadium.GetGoalWidth();
        stadium.GetGoalPost().GetComponentsInChildren(goalPanels);
        defenderPose = ShotCameraMath.GetDefenderPose(aimPose, stadium);
        defenderFov = aimFov;
        streaming = GetComponent<WorldStreaming>();
        streaming?.SetPreview(defenderPose, aimFov);
        zoomPosition = ShotCameraMath.GetZoomPosition(aimPose.position, ball.position, zoomStopDistance);
        runUpProgress = 0f;
        phase = Phase.Zoom;
    }

    internal void SetRunUpProgress(float progress)
    {
        runUpProgress = progress;
    }

    internal void BeginFlight(Vector3 start)
    {
        if (phase != Phase.Zoom)
        {
            return;
        }

        ballStart = start;
        goalDistance = Vector3.Dot(goalCenter - ballStart, forward);
        if (goalDistance <= 0.01f || !gameCamera.enabled)
        {
            ResetForTurn();
            return;
        }

        heading = Vector3.ProjectOnPlane(ball.linearVelocity, Vector3.up).normalized;
        if (heading == Vector3.zero)
        {
            heading = forward;
        }
        launchFrame = Time.frameCount;
        elapsed = 0f;
        phase = Phase.BallFollow;
        gameCamera.nearClipPlane = Mathf.Min(aimNear, 0.03f);
        slowMotion.Begin(ball, slowMotionScale);
    }

    private void LateUpdate()
    {
        if (phase == Phase.Aim)
        {
            return;
        }
        if (!gameCamera.enabled || ball == null || keeper == null)
        {
            ResetForTurn();
            return;
        }
        if (Time.timeScale == 0f)
        {
            return;
        }

        // Derive the unscaled interval from the same clock as the moving ball.
        // The contact frame's delta still belongs to the run-up, before slow motion.
        float delta = Time.frameCount == launchFrame ? 0f : Time.deltaTime / Time.timeScale;
        elapsed += delta;
        // Match the rendered sphere rather than its parent or its spinning axes.
        Vector3 position = ball.transform.position;
        switch (phase)
        {
            case Phase.Zoom:
                ApplyZoom();
                break;
            case Phase.BallFollow:
                FollowBall(position);
                break;
            case Phase.Orbit:
                ApplyOrbit(position);
                break;
            case Phase.Defender:
                if (reachFov > defenderFov)
                {
                    gameCamera.fieldOfView = Mathf.SmoothStep(defenderFov, reachFov, elapsed / 0.32f);
                }
                break;
            case Phase.Clash:
                ApplyClash(position);
                break;
            case Phase.Return:
                ReturnToAim();
                break;
        }
        slowMotion.Tick(delta);
    }

    private void ApplyZoom()
    {
        // Move toward the ball without panning away from the original screen-center direction.
        float t = ShotCameraMath.GetEase(runUpProgress);
        Vector3 position = Vector3.Lerp(aimPose.position, zoomPosition, t);
        SetView(position, aimPose.rotation, Mathf.Lerp(aimFov, zoomFieldOfView, t));
    }

    private void FollowBall(Vector3 position)
    {
        float speed = Vector3.Dot(ball.linearVelocity, forward);
        if (speed <= 0.01f)
        {
            EndShot();
            return;
        }

        float t = ShotCameraMath.GetEase(elapsed / FollowBlendDuration);
        Vector3 offset = Vector3.up * FollowHeight - heading * FollowDistance;
        Vector3 eye = position + Vector3.Lerp(zoomPosition - ballStart, offset, t);
        Quaternion look = Quaternion.LookRotation(heading - offset, Vector3.up);
        SetView(eye, Quaternion.Slerp(aimPose.rotation, look, t), Mathf.Lerp(zoomFieldOfView, followFieldOfView, t));

        // Signed depth ignores the height and sideways travel of corner shots.
        if (Vector3.Dot(position - ballStart, forward) > goalDistance * 0.5f)
        {
            orbitProgress = 0f;
            orbitStartAngle = Vector3.SignedAngle(forward, heading, Vector3.up);
            orbitSide = Mathf.Sign(orbitStartAngle);
            elapsed = 0f;
            phase = Phase.Orbit;
        }
    }

    private void ApplyOrbit(Vector3 position)
    {
        // The keeper must see a fast shot before it reaches the goal. A deflection
        // cannot rewind the orbit, and a weak shot cannot leave it hanging.
        float depth = Vector3.Dot(position - ballStart, forward) / goalDistance;
        const float pullBackStart = 0.25f;
        float previous = orbitProgress;
        orbitProgress = Mathf.Max(orbitProgress, ShotCameraMath.GetOrbitProgress(depth, elapsed));
        if (previous < pullBackStart && orbitProgress >= pullBackStart)
        {
            // Lock the destination once, just as the camera starts to pull away from the ball.
            // The keeper may have moved to the other post before the shot.
            Vector3 end = ballStart + heading * (goalDistance / Mathf.Max(0.01f, Vector3.Dot(heading, forward)));
            end.y = goalCenter.y;
            defenderPose.position = ShotCameraMath.GetDefenderAnchor(defenderPose.position,
                goalCenter, goalWidth, forward, keeper.position, end);
            float required = Mathf.Max(GetRequiredFov(keeper.position, 0.56f), GetRequiredFov(end, 0.30f));
            defenderFov = Mathf.Clamp(required, aimFov, 90f);
            streaming?.SetPreview(defenderPose, defenderFov);
        }
        if (orbitProgress >= 0.45f && originalMaterials.Count == 0)
        {
            ShowGoalNet();
        }
        if (orbitProgress >= 1f)
        {
            SetView(defenderPose.position, defenderPose.rotation, defenderFov);
            streaming?.ClearPreview();
            // The charge clock runs at normal speed while SaveAttempt advances the ball slowly.
            slowMotion.Restore();
            elapsed = 0f;
            reachFov = defenderFov;
            phase = Phase.Defender;
            DefenderReady?.Invoke();
            return;
        }

        float t = ShotCameraMath.GetEase(orbitProgress);
        Vector3 direction = ShotCameraMath.GetOrbitDirection(forward, orbitStartAngle, orbitSide, t);
        // Pull back along the arc and rise above the keeper before settling behind the net.
        float pullBack = ShotCameraMath.GetEase(Mathf.InverseLerp(pullBackStart, 1f, orbitProgress));
        Vector3 target = defenderPose.position - position;
        float distance = Vector3.Dot(target, forward);
        float radius = Mathf.Lerp(FollowDistance, distance, pullBack);
        Vector3 center = position + Vector3.Lerp(Vector3.up * FollowHeight, target - forward * distance, pullBack);
        center.y += 1.6f * Mathf.Sin(pullBack * Mathf.PI);
        Vector3 eye = center - direction * radius;
        Quaternion track = Quaternion.LookRotation(position + direction * (1f - t) - eye, Vector3.up);
        float settle = ShotCameraMath.GetEase((orbitProgress - 0.55f) / 0.45f);
        SetView(eye, Quaternion.Slerp(track, defenderPose.rotation, settle), Mathf.Lerp(followFieldOfView, defenderFov, settle));
    }

    internal void FrameSave(Vector3 shotTarget)
    {
        if (phase != Phase.Defender)
        {
            return;
        }

        // Hold position and orientation. Only widen for a reach outside the original frame.
        float required = GetRequiredFov(shotTarget);
        reachFov = Mathf.Clamp(required, defenderFov, 90f);
        elapsed = 0f;
    }

    private float GetRequiredFov(Vector3 point, float margin = 0.25f)
    {
        Vector3 local = Quaternion.Inverse(defenderPose.rotation) * (point - defenderPose.position);
        float halfHeight = Mathf.Max(Mathf.Abs(local.y) + 0.2f, (Mathf.Abs(local.x) + margin) / gameCamera.aspect);
        return 2f * Mathf.Atan2(halfHeight, local.z) * Mathf.Rad2Deg;
    }

    internal void BeginClash(Vector3 contact)
    {
        if (phase != Phase.Defender)
        {
            return;
        }

        clashFrom = new Pose(transform.position, transform.rotation);
        clashFov = gameCamera.fieldOfView;
        clashFocus = contact + forward * 0.35f;
        clashFocus.y = Mathf.Lerp(goalCenter.y - 0.14f, contact.y, 0.32f);
        Vector3 side = Vector3.Cross(Vector3.up, forward);
        float sign = Vector3.Dot(contact - goalCenter, side) > 0f ? -1f : 1f;
        clashOffset = side * (3.05f * sign) - forward * 2.25f + Vector3.up * 0.38f;
        pressure = 0f;
        pulse = 0f;
        knockback = false;
        elapsed = 0f;
        phase = Phase.Clash;
    }

    internal void SetClashPressure(float value, float impulse)
    {
        pressure = value;
        pulse = impulse;
    }

    internal void BeginKnockback()
    {
        knockback = true;
        pulse = 0f;
    }

    private void ApplyClash(Vector3 ballPoint)
    {
        float t = ShotCameraMath.GetEase(elapsed / 0.46f);
        Vector3 focus = clashFocus;
        if (knockback)
        {
            focus += forward * Vector3.Dot(ballPoint + forward * 0.35f - clashFocus, forward);
        }
        Vector3 from = clashFrom.position - clashFocus;
        Vector3 offset = Vector3.Slerp(Vector3.ProjectOnPlane(from, Vector3.up),
            Vector3.ProjectOnPlane(clashOffset, Vector3.up), t);
        offset.y = Mathf.Lerp(from.y, clashOffset.y, t) + 0.47f * Mathf.Sin(t * Mathf.PI);
        Vector3 eye = focus + offset + Vector3.up * (0.024f * pulse * Mathf.Sin(elapsed * 41f));

        // Turn with the orbit. Easing the rotation a second time would lose the players mid-arc.
        Vector3 initialLook = clashFrom.position + clashFrom.rotation * Vector3.forward * from.magnitude;
        Vector3 contact = Vector3.Lerp((keeper.position + ballPoint) * 0.5f, focus, t);
        Vector3 target = Vector3.Lerp(initialLook, contact, Mathf.Clamp01(t * 2f));
        Quaternion look = Quaternion.LookRotation(target - eye, Vector3.up);
        float fov = knockback ? 44f : 40f - Mathf.Abs(pressure) * 2.5f - pulse * 0.65f;
        SetView(eye, look, Mathf.Lerp(clashFov, fov, t));
    }

    private void ShowGoalNet()
    {
        if (goalNet == null)
        {
            return;
        }

        // Only swap the goal's four panels. The field markings share their opaque material.
        foreach (MeshRenderer panel in goalPanels)
        {
            originalMaterials.Add(panel.sharedMaterial);
            panel.sharedMaterial = goalNet;
        }
    }

    private void RestoreGoal()
    {
        for (int i = 0; i < originalMaterials.Count; i++)
        {
            if (goalPanels[i] != null)
            {
                goalPanels[i].sharedMaterial = originalMaterials[i];
            }
        }
        originalMaterials.Clear();
        goalPanels.Clear();
    }

    internal void EndShot()
    {
        if (phase == Phase.Aim || phase == Phase.Return)
        {
            return;
        }

        slowMotion.Restore();
        returnPose = new Pose(transform.position, transform.rotation);
        streaming?.SetPreview(aimPose, aimFov);
        returnFov = gameCamera.fieldOfView;
        returnDelay = phase == Phase.Defender || phase == Phase.Clash ? SaveHoldDuration : 0f;
        elapsed = 0f;
        phase = Phase.Return;
    }

    private void ReturnToAim()
    {
        if (elapsed < returnDelay)
        {
            return;
        }
        if (elapsed >= returnDelay + ReturnDuration)
        {
            ResetForTurn();
            return;
        }

        float t = ShotCameraMath.GetEase((elapsed - returnDelay) / ReturnDuration);
        Vector3 position = Vector3.Lerp(returnPose.position, aimPose.position, t);
        position.y += Mathf.Sin(t * Mathf.PI) * 2f;
        if (originalMaterials.Count > 0 && Vector3.Dot(position - goalCenter, forward) < 0f)
        {
            RestoreGoal();
        }
        Quaternion rotation = Quaternion.Slerp(returnPose.rotation, aimPose.rotation, t);
        SetView(position, rotation, Mathf.Lerp(returnFov, aimFov, t));
    }

    private void SetView(Vector3 position, Quaternion rotation, float fieldOfView)
    {
        transform.SetPositionAndRotation(position, rotation);
        gameCamera.fieldOfView = fieldOfView;
    }

    internal void ResetForTurn()
    {
        streaming?.ClearPreview();
        if (phase == Phase.Aim)
        {
            return;
        }

        slowMotion.Restore();
        RestoreGoal();
        if (gameCamera != null)
        {
            SetView(aimPose.position, aimPose.rotation, aimFov);
            gameCamera.nearClipPlane = aimNear;
        }
        phase = Phase.Aim;
        ball = null;
        keeper = null;
    }

    private void OnDisable()
    {
        ResetForTurn();
    }
}
