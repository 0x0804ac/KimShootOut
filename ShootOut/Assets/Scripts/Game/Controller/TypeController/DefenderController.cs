using UnityEngine;

internal sealed class DefenderController : ITypeController
{
    private readonly IPenaltyRound round;
    private readonly Stadium stadium;
    private readonly CanvasUI hud;
    private Vector2 aim;
    private bool locked;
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
        aim = Vector2.one * 0.5f;
        locked = false;
        charging = false;
        chargeTime = 0f;
        power = 0f;
    }

    public void Tick(PlayerController player, IPlayerInput input)
    {
        if (!round.GetCanDefend())
        {
            return;
        }

        DefenseCommand command = input.ReadDefense(locked, chargeTime);
        if (!locked || command.select)
        {
            aim = command.aim;
        }
        if (command.select)
        {
            locked = true;
            power = 0f;
            charging = false;
        }
        if (locked && command.startCharge)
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

        hud.SetDefenseAim(aim, GetRadius(), power, locked, charging);
    }

    internal float GetPower()
    {
        return power;
    }

    internal Vector3 GetTarget()
    {
        return stadium.GetGoalPoint(locked ? aim : Vector2.one * 0.5f);
    }

    internal float GetRadius()
    {
        return Mathf.Lerp(0.18f, 1.1f, power);
    }

    internal bool GetCanSave(Vector3 shotTarget, float shotPower)
    {
        Vector3 offset = shotTarget - GetTarget();
        float radius = GetRadius();
        return locked && power > 0f && power >= shotPower && offset.sqrMagnitude <= radius * radius;
    }
}
