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
    internal Vector2 aim;
    internal bool select;
    internal bool startCharge;
    internal bool release;
}

internal interface IPlayerInput
{
    void BeginTurn();
    AttackCommand ReadAttack(bool aimLocked, float chargeTime);
    bool TryGetShotTarget(out Vector3 target);
    DefenseCommand ReadDefense(bool aimLocked, float chargeTime);
}

internal interface IPlayerInputBinding : IDisposable
{
    void SetEnabled(bool enabled);
}
