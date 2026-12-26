using UnityEngine;

public enum PlayerRole
{
    Waiting,
    Attacker,
    Goalkeeper
}

public class PlayerController : MonoBehaviour
{
    [SerializeField] private float speed = 5f;
    [SerializeField] private PlayerView view;

    private IPlayerInput input;
    private LocalPlayerInput localInput;
    private ITypeController handler;
    private PlayerRole role;
    private bool inputActive;

    public PlayerRole GetRole()
    {
        return role;
    }

    public bool GetIsLocal()
    {
        return localInput != null;
    }

    internal float GetSpeed()
    {
        return speed;
    }

    internal PlayerView GetView()
    {
        return view;
    }

    internal void InitLocal(int team, Camera camera, Stadium stadium, CanvasUI hud)
    {
        localInput = new LocalPlayerInput(camera, stadium, hud);
        Init(team, localInput);
    }

    internal void Init(int team, IPlayerInput source)
    {
        input = source;
        if (view != null)
        {
            view.SetTeam(team);
        }
        else
        {
            Debug.LogError("PlayerView is missing. This player will run without animations.", this);
        }
        SetInputActive(false);
    }

    internal void SetRole(PlayerRole role, ITypeController handler, Vector3 position, Vector3 facing, float idlePhase = 0f)
    {
        this.role = role;
        this.handler = handler;
        SetInputActive(role != PlayerRole.Waiting);
        input.BeginTurn();
        transform.SetPositionAndRotation(position, Quaternion.LookRotation(facing));
        view?.SetRole(role, idlePhase);
    }

    internal void ReleaseRole()
    {
        SetInputActive(false);
        handler = null;
        role = PlayerRole.Waiting;
        if (view != null)
        {
            view.ResetPose();
        }
    }

    internal void Tick()
    {
        if (isActiveAndEnabled && handler != null)
        {
            Vector3 previous = transform.position;
            handler.Tick(this, input);
            // Use actual displacement so the player stops running at a movement limit.
            float step = speed * Time.deltaTime;
            Vector3 movement = step > 0f ? (transform.position - previous) / step : Vector3.zero;
            view?.SetMovement(transform.InverseTransformDirection(Vector3.ClampMagnitude(movement, 1f)));
        }
    }

    internal bool ReadClashTap(float elapsed)
    {
        return inputActive && isActiveAndEnabled && input.ReadClashTap(elapsed);
    }

    internal void ShowAim(bool selecting, float power)
    {
        if (localInput != null)
        {
            localInput.ShowAim(selecting, power);
        }
    }

    private void OnEnable()
    {
        SetInputEnabled(inputActive);
    }

    private void OnDisable()
    {
        SetInputEnabled(false);
    }

    internal void SetInputActive(bool active)
    {
        inputActive = active;
        SetInputEnabled(active && isActiveAndEnabled);
    }

    private void SetInputEnabled(bool enabled)
    {
        if (input is IPlayerInputBinding binding)
        {
            binding.SetEnabled(enabled);
        }
    }

    private void OnDestroy()
    {
        Shutdown();
    }

    internal void Shutdown()
    {
        ReleaseRole();
        if (input is IPlayerInputBinding binding)
        {
            binding.Dispose();
        }
        localInput = null;
        input = null;
    }
}
