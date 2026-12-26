using ShootOut.Core.Resources;
using UnityEngine;

public abstract class GameSystem : MonoBehaviour
{
    public abstract void Init(ResourceGroup resources);

    public virtual void Tick()
    {
    }

    public virtual void FixedTick()
    {

    }
    
    public abstract void Shutdown();
}
