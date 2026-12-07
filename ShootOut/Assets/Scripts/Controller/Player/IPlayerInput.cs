using System;
using UnityEngine;

internal struct AttackCommand
{
    internal Vector2 move;
    internal bool toggleAim;
    internal bool startCharge;
    internal bool release;
}

internal struct DefenseCommand
{
    internal float move;
    internal bool dive;
}

internal interface IPlayerInput
{
    void BeginTurn();
    AttackCommand ReadAttack(bool aimLocked, float chargeTime);
    bool TryGetShotTarget(out Vector3 target);
    DefenseCommand ReadDefense(bool ballInFlight, float lateral);
}

internal interface IPlayerInputBinding : IDisposable
{
    void SetEnabled(bool enabled);
}
