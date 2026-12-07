using UnityEngine;

internal sealed class DefenderController : ITypeController
{
    private readonly IPenaltyRound round;
    private readonly Stadium stadium;
    private float lateral;
    private float diveDirection;
    private float diveRemaining;
    private bool dived;

    internal DefenderController(IPenaltyRound round, Stadium stadium)
    {
        this.round = round;
        this.stadium = stadium;
    }

    public void Reset()
    {
        lateral = 0f;
        diveDirection = 0f;
        diveRemaining = 0f;
        dived = false;
    }

    public void Tick(PlayerController player, IPlayerInput input)
    {
        bool ballInFlight = round.GetBallInFlight();
        if (!round.GetCanShoot() && !ballInFlight)
        {
            return;
        }

        DefenseCommand command = input.ReadDefense(ballInFlight, lateral);
        if (command.dive && !dived && Mathf.Abs(command.move) > 0.05f)
        {
            dived = true;
            diveDirection = Mathf.Sign(command.move);
            diveRemaining = 0.18f;
        }

        float speed = player.GetSpeed() * command.move;
        if (diveRemaining > 0f)
        {
            speed = player.GetSpeed() * 2.5f * diveDirection;
            diveRemaining -= Time.deltaTime;
        }

        float limit = stadium.GetGoalWidth() * 0.5f - 0.5f;
        lateral = Mathf.Clamp(lateral + speed * Time.deltaTime, -limit, limit);
        player.transform.position = stadium.GetKeeperSpot() + stadium.GetAcrossGoal() * lateral;
    }
}
