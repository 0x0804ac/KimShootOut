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
    [SerializeField] private MeshRenderer meshRenderer;
    [SerializeField] private Material[] materials;

    private IPlayerInput input;
    private LocalPlayerInput localInput;
    private ITypeController handler;
    private PlayerRole role;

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

    internal void InitLocal(int team, Camera camera, Stadium stadium, CanvasUI hud)
    {
        localInput = new LocalPlayerInput(camera, stadium, hud);
        Init(team, localInput);
    }

    internal void Init(int team, IPlayerInput source)
    {
        input = source;
        meshRenderer.sharedMaterial = materials[team];
        SetInputEnabled(isActiveAndEnabled);
    }

    internal void SetRole(PlayerRole role, ITypeController handler, Vector3 position, Vector3 facing)
    {
        this.role = role;
        this.handler = handler;
        input.BeginTurn();
        transform.SetPositionAndRotation(position, Quaternion.LookRotation(facing));
    }

    internal void ReleaseRole()
    {
        handler = null;
        role = PlayerRole.Waiting;
    }

    internal void Tick()
    {
        if (isActiveAndEnabled && handler != null)
        {
            handler.Tick(this, input);
        }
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
        SetInputEnabled(true);
    }

    private void OnDisable()
    {
        SetInputEnabled(false);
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
