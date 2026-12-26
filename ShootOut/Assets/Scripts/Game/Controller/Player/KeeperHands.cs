using UnityEngine;

// The Humanoid IK callback has to live on the X Bot Animator, below the player root.
[DisallowMultipleComponent]
[RequireComponent(typeof(Animator))]
public sealed class KeeperHands : MonoBehaviour
{
    private Animator animator;
    private Vector3 left;
    private Vector3 right;
    private float weight;
    private bool releasing;

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    internal void SetTarget(Vector3 point, Vector3 across, Vector3 forward)
    {
        ResetReach();
        Vector3 wrists = point - forward * 0.10f - Vector3.up * 0.04f;
        left = wrists - across * 0.12f;
        right = wrists + across * 0.12f;
    }

    internal void SetProgress(float progress)
    {
        weight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.95f, progress));
    }

    internal void Release()
    {
        releasing = true;
    }

    internal void ResetReach()
    {
        weight = 0f;
        releasing = false;
    }

    private void OnAnimatorIK(int layerIndex)
    {
        if (weight <= 0f)
        {
            return;
        }
        animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, weight);
        animator.SetIKPositionWeight(AvatarIKGoal.RightHand, weight);
        animator.SetIKPosition(AvatarIKGoal.LeftHand, left);
        animator.SetIKPosition(AvatarIKGoal.RightHand, right);
        if (releasing)
        {
            weight = Mathf.MoveTowards(weight, 0f, Time.deltaTime / 0.18f);
        }
    }
}
