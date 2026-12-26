using UnityEngine;

internal sealed class BotPlayerInput : IPlayerInput
{
    private readonly Stadium stadium;
    private Vector2 goalAim;
    private float aimTime;
    private float releaseTime;
    private float reactionTime;
    private bool committed;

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
        committed = false;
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

    public DefenseCommand ReadDefense(bool aimLocked, float chargeTime)
    {
        DefenseCommand command = default;
        if (committed)
        {
            return command;
        }
        if (aimLocked)
        {
            command.release = chargeTime >= releaseTime;
            committed = command.release;
            return command;
        }

        command.aim = Vector2.one * 0.5f;
        reactionTime += Time.deltaTime;
        if (reactionTime >= 0.65f)
        {
            // Estimate the trajectory from the visible ball without reading the attacker's choice.
            Vector3 offset = stadium.GetBallRigidbody().position - stadium.GetGoalPoint(Vector2.zero);
            float x = Vector3.Dot(offset, stadium.GetAcrossGoal()) / stadium.GetGoalWidth();
            float y = offset.y / stadium.GetGoalHeight();
            command.aim.x = Mathf.Clamp01(0.5f + (x - 0.5f) / 0.75f + Random.Range(-0.12f, 0.12f));
            command.aim.y = Mathf.Clamp01(y + Random.Range(-0.24f, 0.18f));
            releaseTime = Random.Range(0.4f, 0.98f);
            command.select = true;
            command.startCharge = true;
        }
        return command;
    }
}
