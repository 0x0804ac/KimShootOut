using UnityEngine;
using UnityEngine.Windows;

internal sealed class LocalPlayerInput : IPlayerInput, IPlayerInputBinding
{
    private readonly UserInputs actions;
    private readonly MouseController mouse;
    private readonly CanvasUI hud;

    internal LocalPlayerInput(Camera camera, Stadium stadium, CanvasUI hud)
    {
        this.hud = hud;
        mouse = new MouseController(camera, stadium.GetGoalCollider(), hud.GetMouseCursor().rectTransform);
        actions = new UserInputs();
    }

    

    public void SetEnabled(bool enabled)
    {
        if (enabled)
        {
            actions.Player.Enable();
        }
        else
        {
            actions.Player.Disable();
        }
    }

    public void BeginTurn()
    {
    }

    public AttackCommand ReadAttack(bool aimLocked, float chargeTime)
    {
        UserInputs.PlayerActions input = actions.Player;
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

    public DefenseCommand ReadDefense(bool ballInFlight, float lateral)
    {
        UserInputs.PlayerActions input = actions.Player;
        DefenseCommand command = default;
        command.move = input.Move.ReadValue<Vector2>().x;
        command.dive = input.Action.WasPressedThisFrame();
        return command;
    }

    internal void ShowAim(bool selecting, float power)
    {
        hud.GetMouseCursor().enabled = selecting;
        hud.SetCharge(power);
    }

    public void Dispose()
    {
        actions.Player.Disable();
        actions.Dispose();
    }
}
