using UnityEngine;

internal sealed class AttackerController : ITypeController
{
    private readonly IPenaltyRound round;
    private readonly Stadium stadium;
    private bool aimLocked;
    private bool charging;
    private float chargeTime;

    internal AttackerController(IPenaltyRound round, Stadium stadium)
    {
        this.round = round;
        this.stadium = stadium;
    }

    public void Reset()
    {
        aimLocked = false;
        charging = false;
        chargeTime = 0f;
    }

    public void Tick(PlayerController player, IPlayerInput input)
    {
        if (!round.GetCanShoot())
        {
            return;
        }

        AttackCommand command = input.ReadAttack(aimLocked, chargeTime);
        if (!aimLocked && command.move != Vector2.zero)
        {
            MoveBehindBall(player, command.move);
        }
        if (command.toggleAim)
        {
            aimLocked = !aimLocked;
            charging = false;
            chargeTime = 0f;
        }
        if (aimLocked && command.startCharge)
        {
            charging = true;
        }
        if (charging)
        {
            chargeTime += Time.deltaTime;
        }

        float power = Mathf.PingPong(chargeTime, 1f);
        player.ShowAim(!aimLocked, power);
        bool expired = round.GetAttackExpired();
        if (expired || (charging && command.release))
        {
            charging = false;
            if (input.TryGetShotTarget(out Vector3 target))
            {
                round.Shoot(player, target, power);
            }
            else if (expired)
            {
                round.Shoot(player, stadium.GetGoalPoint(Vector2.one * 0.5f), power);
            }
        }
    }

    private void MoveBehindBall(PlayerController player, Vector2 move)
    {
        Vector3 direction = stadium.GetAcrossGoal() * move.x - stadium.GetIntoField() * move.y;
        Vector3 step = direction * (player.GetSpeed() * Time.deltaTime);
        Vector3 kickerSpot = stadium.GetKickerSpot();
        Vector3 offset = player.transform.position + step - kickerSpot;
        player.transform.position = kickerSpot + Vector3.ClampMagnitude(offset, 0.65f);
    }
}
