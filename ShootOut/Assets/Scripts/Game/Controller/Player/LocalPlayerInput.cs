using ShootOut.Core.Input;
using UnityEngine;

internal sealed class LocalPlayerInput : IPlayerInput, IPlayerInputBinding
{
    private readonly InputManager inputManager = InputManager.GetInstance();
    private readonly MouseController mouse;
    private readonly CanvasUI hud;

    internal LocalPlayerInput(Camera camera, Stadium stadium, CanvasUI hud)
    {
        this.hud = hud;
        mouse = new MouseController(camera, stadium.GetGoalCollider(), hud.GetMouseCursor().rectTransform);
    }

    public void SetEnabled(bool enabled)
    {
        if (enabled)
        {
            inputManager.EnableActionMap<GameInput.PlayerActions>();
        }
        else
        {
            inputManager.DisableActionMap<GameInput.PlayerActions>();
        }
    }

    public void BeginTurn()
    {
        mouse.Init();
    }

    public AttackCommand ReadAttack(bool aimLocked, float chargeTime)
    {
        GameInput.PlayerActions input = inputManager.GetMap<GameInput.PlayerActions>();
        AttackCommand command = default;
        command.toggleAim = input.AimConfirm.WasPressedThisFrame();
        if (!aimLocked || command.toggleAim)
        {
            mouse.SetAimPosition(input.Aim.ReadValue<Vector2>());
        }
        if (!aimLocked)
        {
            command.move = input.Move.ReadValue<Vector2>();
        }
        command.startCharge = input.Action.WasPressedThisFrame();
        command.release = input.Action.WasReleasedThisFrame();
        return command;
    }

    public bool TryGetShotTarget(out Vector3 target)
    {
        return mouse.TryGetShotTarget(out target);
    }

    public DefenseCommand ReadDefense(bool aimLocked, float chargeTime)
    {
        GameInput.PlayerActions input = inputManager.GetMap<GameInput.PlayerActions>();
        DefenseCommand command = default;
        bool inside = hud.TryGetDefenseAim(input.Aim.ReadValue<Vector2>(), out command.aim);
        command.select = inside && input.AimConfirm.WasPressedThisFrame();
        command.startCharge = input.Action.WasPressedThisFrame();
        command.release = input.Action.WasReleasedThisFrame();
        return command;
    }

    internal void ShowAim(bool selecting, float power)
    {
        hud.GetMouseCursor().enabled = selecting;
        hud.SetCharge(power);
    }

    public void Dispose()
    {
        SetEnabled(false);
    }
}
