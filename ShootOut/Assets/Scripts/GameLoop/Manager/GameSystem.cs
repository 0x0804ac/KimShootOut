using UnityEngine;

public abstract class GameSystem : MonoBehaviour
{
    public abstract void Init(ResourceManager resources);

    public virtual void Tick()
    {
    }

    public virtual void FixedTick()
    {
    }

    public abstract void Shutdown();
}
