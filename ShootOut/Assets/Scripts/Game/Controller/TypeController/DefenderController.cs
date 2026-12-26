using UnityEngine;

internal sealed class DefenderController : ITypeController
{
    private readonly IPenaltyRound round;
    private readonly Stadium stadium;
    private readonly CanvasUI hud;
    private bool charging;
    private float chargeTime;
    private float power;

    internal DefenderController(IPenaltyRound round, Stadium stadium, CanvasUI hud)
    {
        this.round = round;
        this.stadium = stadium;
        this.hud = hud;
    }

    public void Reset()
    {
        charging = false;
        chargeTime = 0f;
        power = 0f;
    }

    public void Tick(PlayerController player, IPlayerInput input)
    {
        if (round.GetCanShoot())
        {
            // The keeper faces the camera during the attack, so use the attacking screen axis.
            Vector3 center = stadium.GetKeeperSpot();
            Vector3 across = stadium.GetAcrossGoal();
            float offset = Vector3.Dot(player.transform.position - center, across);
            float step = input.ReadKeeperMove(offset) * player.GetSpeed() * Time.deltaTime;
            float limit = stadium.GetGoalWidth() * 0.5f - 0.55f;
            player.transform.position = center + across * Mathf.Clamp(offset + step, -limit, limit);
            return;
        }
        if (!round.GetCanDefend())
        {
            return;
        }

        DefenseCommand command = input.ReadDefense(charging, chargeTime);
        if (command.startCharge)
        {
            charging = true;
            chargeTime = 0f;
        }
        if (charging)
        {
            chargeTime += Time.deltaTime;
            power = Mathf.PingPong(chargeTime, 1f);
            if (command.release)
            {
                charging = false;
            }
        }

        hud.SetDefensePower(power, charging);
    }

    internal float GetPower()
    {
        return power;
    }
}
