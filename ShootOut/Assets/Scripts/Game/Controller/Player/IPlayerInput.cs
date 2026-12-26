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
    internal bool startCharge;
    internal bool release;
}

internal interface IPlayerInput
{
    void BeginTurn();
    AttackCommand ReadAttack(bool aimLocked, float chargeTime);
    bool TryGetShotTarget(out Vector3 target);
    float ReadKeeperMove(float offset);
    bool ReadClashTap(float elapsed);
    DefenseCommand ReadDefense(bool charging, float chargeTime);
}

internal interface IPlayerInputBinding : IDisposable
{
    void SetEnabled(bool enabled);
}
