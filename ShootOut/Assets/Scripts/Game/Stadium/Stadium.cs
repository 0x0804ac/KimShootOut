using UnityEngine;
using ShootOut.Core;

public class Stadium : MonoBehaviour
{
    [SerializeField] private GameObject ball;
    [SerializeField] private GameObject goalPost;

    private static Stadium instance;
    private Rigidbody ballRigidbody;
    private BoxCollider goalCollider;
    private Vector3 penaltySpot;
    private Quaternion ballRotation;
    private float ballRadius;
    private float goalLineClearance;

    public Rigidbody GetBallRigidbody()
    {
        return ballRigidbody;
    }

    public float GetBallRadius()
    {
        return ballRadius;
    }

    private void SetBallRigidbody(Rigidbody ballRigidbody)
    {
        this.ballRigidbody = ballRigidbody;
    }

    public BoxCollider GetGoalCollider()
    {
        return goalCollider;
    }

    private void SetGoalCollider(BoxCollider goalCollider)
    {
        this.goalCollider = goalCollider;
    }

    public Vector3 GetAcrossGoal()
    {
        return goalCollider.transform.forward;
    }

    public Vector3 GetIntoField()
    {
        return goalCollider.transform.right;
    }

    public float GetGoalWidth()
    {
        return goalCollider.size.z * goalCollider.transform.lossyScale.z;
    }

    public float GetGoalHeight()
    {
        return goalCollider.size.y * goalCollider.transform.lossyScale.y;
    }

    public Vector3 GetKeeperSpot()
    {
        return GetGoalLineStandingSpot() + GetIntoField() * 0.6f;
    }

    private Vector3 GetGoalLineStandingSpot()
    {
        return GetGoalPoint(new Vector2(0.5f, 0f)) + Vector3.up;
    }

    private Vector3 GetBehindPenaltySpot()
    {
        return new Vector3(penaltySpot.x, GetKeeperSpot().y, penaltySpot.z) + GetIntoField() * 1.5f;
    }

    public Vector3 GetKickerSpot()
    {
        return GetBehindPenaltySpot() - GetAcrossGoal() * 1.2f;
    }

    public EResult Init()
    {
        if (instance != null && instance != this)
        {
            return EResult.FAILED;
        }

        instance = this;
        SetBallRigidbody(ball.GetComponentInChildren<Rigidbody>());
        SetGoalCollider(goalPost.GetComponent<BoxCollider>());
        penaltySpot = ballRigidbody.position;
        ballRotation = ballRigidbody.rotation;
        ballRadius = ballRigidbody.GetComponent<SphereCollider>().bounds.extents.x;
        goalLineClearance = ballRadius / goalCollider.transform.lossyScale.x;
        return EResult.SUCCESS;
    }

    public static Stadium GetInstance()
    {
        return instance;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    public GameObject GetBall()
    {
        return ball;
    }

    public GameObject GetGoalPost()
    {
        return goalPost;
    }

    public Vector3 GetWaitingSpot(int team, int seat)
    {
        const float distanceBehindGoal = 4.75f;
        const float clearanceFromPost = 1.5f;
        const float seatSpacing = 1.2f;
        float side = team == 0 ? -1f : 1f;
        float lateralDistance = GetGoalWidth() * 0.5f + clearanceFromPost + seat * seatSpacing;
        Vector3 rowCenter = GetGoalLineStandingSpot() - GetIntoField() * distanceBehindGoal;
        return rowCenter + GetAcrossGoal() * (side * lateralDistance);
    }

    public Vector3 GetGoalPoint(Vector2 aim)
    {
        Vector3 offset = new Vector3(0f, (aim.y - 0.5f) * goalCollider.size.y, (aim.x - 0.5f) * goalCollider.size.z);
        return goalCollider.transform.TransformPoint(goalCollider.center + offset);
    }

    public void ResetBall()
    {
        if (!ballRigidbody.isKinematic)
        {
            ballRigidbody.linearVelocity = Vector3.zero;
            ballRigidbody.angularVelocity = Vector3.zero;
        }
        ballRigidbody.isKinematic = true;
        ballRigidbody.position = penaltySpot;
        ballRigidbody.rotation = ballRotation;
    }

    public void Kick(Vector3 target, float power)
    {
        Vector3 displacement = target - ballRigidbody.position;
        float flightTime = displacement.magnitude / Mathf.Lerp(12f, 28f, power);
        ballRigidbody.isKinematic = false;
        ballRigidbody.linearVelocity = displacement / flightTime - Physics.gravity * (0.5f * flightTime);
    }

    public bool CrossedGoalLine(Vector3 from, Vector3 to)
    {
        Vector3 a = goalCollider.transform.InverseTransformPoint(from) - goalCollider.center;
        Vector3 b = goalCollider.transform.InverseTransformPoint(to) - goalCollider.center;
        // The trailing edge of the ball must pass the line between the posts.
        float before = a.x + goalLineClearance;
        float after = b.x + goalLineClearance;
        if (before <= 0f || after > 0f)
        {
            return false;
        }

        Vector3 crossing = Vector3.Lerp(a, b, before / (before - after));
        return Mathf.Abs(crossing.y) <= goalCollider.size.y * 0.5f && Mathf.Abs(crossing.z) <= goalCollider.size.z * 0.5f;
    }
}
