using System;
using UnityEngine;

public abstract class CoreSystem<T>: Singleton<T>, IDisposable where T : CoreSystem<T>
{ 
    protected CoreSystem() { }

    public abstract void Dispose();
}