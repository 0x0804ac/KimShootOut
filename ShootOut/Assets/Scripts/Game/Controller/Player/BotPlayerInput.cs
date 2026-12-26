using UnityEngine;

internal sealed class BotPlayerInput : IPlayerInput
{
    private readonly Stadium stadium;
    private Vector2 goalAim;
    private float aimTime;
    private float releaseTime;
    private float reactionTime;
    private bool committed;
    private float aimDuration;
    private float keeperOffset;
    private float nextTap;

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
        aimDuration = Random.Range(3.5f, 6f);
        keeperOffset = Random.Range(-0.25f, 0.25f) * stadium.GetGoalWidth();
        nextTap = Random.Range(0.18f, 0.34f);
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
            if (aimTime >= aimDuration)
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

    public float ReadKeeperMove(float offset)
    {
        return Mathf.Clamp((keeperOffset - offset) * 3f, -0.58f, 0.58f);
    }

    public bool ReadClashTap(float elapsed)
    {
        if (elapsed < nextTap)
        {
            return false;
        }
        nextTap += Random.Range(0.18f, 0.32f);
        return true;
    }

    public DefenseCommand ReadDefense(bool charging, float chargeTime)
    {
        DefenseCommand command = default;
        if (committed)
        {
            return command;
        }
        if (charging)
        {
            command.release = chargeTime >= releaseTime;
            committed = command.release;
            return command;
        }

        reactionTime += Time.deltaTime;
        if (reactionTime >= 0.65f)
        {
            releaseTime = Random.Range(0.4f, 0.98f);
            command.startCharge = true;
        }
        return command;
    }
}
