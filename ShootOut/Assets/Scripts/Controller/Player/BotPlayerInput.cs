using UnityEngine;

internal sealed class BotPlayerInput : IPlayerInput
{
    private readonly Stadium stadium;
    private Vector2 goalAim;
    private float aimTime;
    private float releaseTime;
    private float reactionTime;

    internal BotPlayerInput(Stadium stadium)
    {
        this.stadium = stadium;
    }

    public void BeginTurn()
    {
        goalAim = new Vector2(0.5f, 0.5f);
        aimTime = 0f;
        releaseTime = 0f;
        reactionTime = 0f;
    }

    public AttackCommand ReadAttack(bool aimLocked, float chargeTime)
    {
        AttackCommand command = default;
        if (aimLocked)
        {
            command.release = chargeTime >= releaseTime;
        }
        else
        {
            aimTime += Time.deltaTime;
            if (aimTime >= 0.6f)
            {
                goalAim = new Vector2(Random.Range(0.08f, 0.92f), Random.Range(0.12f, 0.88f));
                command.toggleAim = true;
                command.startCharge = true;
                releaseTime = Random.Range(0.45f, 0.95f);
            }
        }
        return command;
    }

    public bool TryGetShotTarget(out Vector3 target)
    {
        target = stadium.GetGoalPoint(goalAim);
        return true;
    }

    public DefenseCommand ReadDefense(bool ballInFlight, float lateral)
    {
        DefenseCommand command = default;
        if (ballInFlight)
        {
            reactionTime += Time.deltaTime;
            if (reactionTime >= 0.2f)
            {
                Vector3 toBall = stadium.GetBallRigidbody().position - stadium.GetKeeperSpot();
                float offset = Vector3.Dot(toBall, stadium.GetAcrossGoal()) - lateral;
                command.move = Mathf.Clamp(offset * 2f, -1f, 1f);
                command.dive = Mathf.Abs(offset) > 0.6f && Vector3.Dot(toBall, stadium.GetIntoField()) < 4f;
            }
        }
        return command;
    }
}
