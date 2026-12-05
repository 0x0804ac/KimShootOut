using System;
using UnityEngine;

public abstract class Singleton<T>
    where T : Singleton<T>
{
    private static Lazy<T> instance = new Lazy<T>(createInstance);

    private static T createInstance()
    {
        return (T)Activator.CreateInstance(typeof(T), true);
    }

    protected Singleton()
    { 
    
    }

    public static T GetInstance()
    {
        return instance.Value;
    }
}
