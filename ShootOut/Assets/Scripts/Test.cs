using UnityEngine;
using UnityEngine.InputSystem;

public class Test : MonoBehaviour
{
    void Update()
    {
        if (Keyboard.current?.aKey.wasPressedThisFrame == true)
            logMemory();
    }

    private static void logMemory()
    {
        Debug.Log($"Graphics memory: {MemoryProfiler.GetGraphicsMemory()} MB");
        Debug.Log($"System memory: {MemoryProfiler.GetSystemMemory()} MB");
        Debug.Log($"Allocated memory: {MemoryProfiler.GetTotalAllocatedMemory()} MB");
        Debug.Log($"Reserved memory: {MemoryProfiler.GetTotalReservedMemory()} MB");
        var status = WindowsMemoryMonitor.GetSystemMemoryStatus();
        if (status.availableMB > 0 || status.usagePercent > 0)
            Debug.Log($"Available system memory: {status.availableMB:0.##} MB ({status.usagePercent}% used)");
    }
}
