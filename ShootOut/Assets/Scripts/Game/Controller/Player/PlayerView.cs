using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerView : MonoBehaviour
{
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Animator animator;
    [SerializeField] private SkinnedMeshRenderer surface;
    [SerializeField] private Material[] teamMaterials;
    [Tooltip("Right-foot contact position in VisualRoot's local XZ plane, with root motion disabled.")]
    [SerializeField] private Vector2 kickContact;

    private static readonly int Waiting = Animator.StringToHash("Base Layer.Waiting");
    private static readonly int AttackMove = Animator.StringToHash("Base Layer.AttackMove");
    private static readonly int KeeperMove = Animator.StringToHash("Base Layer.KeeperMove");
    private static readonly int KickReady = Animator.StringToHash("Base Layer.KickReady");
    private static readonly int KickFollow = Animator.StringToHash("Base Layer.KickFollow");
    private static readonly int DiveLeft = Animator.StringToHash("Base Layer.DiveLeft");
    private static readonly int DiveRight = Animator.StringToHash("Base Layer.DiveRight");
    private static readonly int BlockLow = Animator.StringToHash("Base Layer.BlockLow");
    private static readonly int BlockChest = Animator.StringToHash("Base Layer.BlockChest");
    private static readonly int BlockHigh = Animator.StringToHash("Base Layer.BlockHigh");
    private static readonly int MoveX = Animator.StringToHash("MoveX");
    private static readonly int MoveZ = Animator.StringToHash("MoveZ");
    private static readonly int KickTime = Animator.StringToHash("KickTime");
    private static readonly int DiveTime = Animator.StringToHash("DiveTime");

    // Normalized times in the original 45-frame penalty kick.
    private const float RunUpTime = 10f / 45f;
    private const float SwingTime = 20f / 45f;
    private const float ContactTime = 22f / 45f;

    private Vector3 restPosition;
    private Vector3 strikePosition;
    private KeeperHands hands;
    private float saveContact;
    private float jumpHeight;
    private float landingTime;
    private bool saving;

    private void Awake()
    {
        restPosition = visualRoot.localPosition;
    }

    internal void SetTeam(int team)
    {
        surface.sharedMaterial = teamMaterials[team];
    }

    internal void ResetPose()
    {
        visualRoot.localPosition = restPosition;
        visualRoot.localRotation = Quaternion.identity;
        saving = false;
        landingTime = 0f;
        hands?.ResetReach();
    }

    internal void SetRole(PlayerRole role, float idlePhase)
    {
        ResetPose();
        animator.SetFloat(MoveX, 0f);
        animator.SetFloat(MoveZ, 0f);
        animator.SetFloat(KickTime, 0f);
        animator.SetFloat(DiveTime, 0f);
        switch (role)
        {
            case PlayerRole.Attacker:
                animator.Play(AttackMove, 0, 0f);
                break;
            case PlayerRole.Goalkeeper:
                animator.Play(KeeperMove, 0, 0f);
                break;
            default:
                animator.Play(Waiting, 0, idlePhase);
                break;
        }
    }

    internal void SetMovement(Vector3 localMovement)
    {
        animator.SetFloat(MoveX, localMovement.x);
        animator.SetFloat(MoveZ, localMovement.z);
    }

    internal void BeginKeeperMove(Vector3 localDirection, bool jog)
    {
        SetMovement(localDirection);
        if (jog || Mathf.Abs(localDirection.z) > 0.5f)
        {
            // Reuse the four-way jog clips for long runs and steps into or out of the goal.
            animator.CrossFadeInFixedTime(AttackMove, 0.07f);
        }
    }

    internal void BeginRunUp(Vector3 ballPosition, Vector3 target, float ballRadius)
    {
        Vector3 contact = ballPosition - (target - ballPosition).normalized * ballRadius;
        strikePosition = GetStrikePosition(contact);
        animator.SetFloat(KickTime, RunUpTime);
        animator.CrossFadeInFixedTime(KickReady, 0.06f);
    }

    internal void SetRunUpProgress(float progress)
    {
        visualRoot.localPosition = Vector3.Lerp(restPosition, strikePosition, progress);
        animator.SetFloat(KickTime, Mathf.Lerp(RunUpTime, SwingTime, progress));
    }

    internal void SetSwingProgress(float progress)
    {
        animator.SetFloat(KickTime, Mathf.Lerp(SwingTime, ContactTime, progress));
    }

    internal void PlayFollowThrough()
    {
        animator.Play(KickFollow, 0, ContactTime);
    }

    private Vector3 GetStrikePosition(Vector3 contact)
    {
        Vector3 local = transform.InverseTransformPoint(contact);
        return new Vector3(local.x - kickContact.x, restPosition.y, local.z - kickContact.y);
    }

    internal void BeginSave(float lateral, float height, bool dive, Vector3 contact, float lift, bool grounded = false)
    {
        if (hands == null)
        {
            hands = animator.gameObject.AddComponent<KeeperHands>();
        }
        hands.SetTarget(contact, transform.right, transform.forward);
        saving = true;
        jumpHeight = lift;
        int state;
        if (dive)
        {
            state = lateral < 0f ? DiveLeft : DiveRight;
            saveContact = 1f;
        }
        else if (height < 0.95f)
        {
            state = BlockLow;
            saveContact = Mathf.Lerp(21f, 12f, Mathf.InverseLerp(0.46f, 0.86f, height)) / 62f;
        }
        else if (height > 1.65f)
        {
            state = BlockHigh;
            // Frame 16 is the last planted frame of the high catch. IK supplies the remaining reach.
            float frame = grounded ? 16f : Mathf.Lerp(16f, 24f, Mathf.InverseLerp(1.65f, 2.3f, height));
            saveContact = frame / 82f;
        }
        else
        {
            state = BlockChest;
            saveContact = Mathf.Lerp(5f, 12f, Mathf.InverseLerp(0.95f, 1.38f, height)) / 29f;
        }

        animator.SetFloat(DiveTime, 0f);
        animator.CrossFadeInFixedTime(state, 0.07f);
    }

    internal void SetSaveProgress(float progress)
    {
        if (!saving)
        {
            return;
        }
        hands.SetProgress(progress);
        animator.SetFloat(DiveTime, progress * saveContact);
        visualRoot.localPosition = restPosition + Vector3.up * (jumpHeight * progress * (2f - progress));
    }

    internal void SetClashPose(Vector3 ballPoint, float lean)
    {
        hands.SetTarget(ballPoint, transform.right, transform.forward);
        hands.SetProgress(1f);
        // Pivot about the hips so a hard shove lifts the feet and the hands stay near the ball.
        visualRoot.localRotation = Quaternion.Euler(lean, 0f, 0f);
        visualRoot.localPosition = visualRoot.localRotation * restPosition;
    }

    private void LateUpdate()
    {
        if (landingTime > 0f)
        {
            landingTime = Mathf.Max(0f, landingTime - Time.deltaTime);
            float t = 1f - landingTime / 0.32f;
            visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, Quaternion.identity, t);
            visualRoot.localPosition = visualRoot.localRotation * restPosition + Vector3.up * (jumpHeight * (1f - t * t));
        }
    }

    internal void BeginLanding(float standingY)
    {
        // Transfer the jump height to the visual for landing without dragging the box down with the ball.
        Vector3 root = transform.position;
        jumpHeight = Mathf.Max(0f, root.y - standingY);
        root.y = standingY;
        transform.position = root;
        visualRoot.localPosition = visualRoot.localRotation * restPosition + Vector3.up * jumpHeight;
    }

    internal void EndTurn()
    {
        SetMovement(Vector3.zero);
        if (saving)
        {
            saving = false;
            hands.Release();
            landingTime = 0.32f;
            animator.CrossFadeInFixedTime(KeeperMove, 0.32f);
        }
    }
}
