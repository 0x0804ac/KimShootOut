using System;
using ResourceMetadataTool;
using UnityEngine;
using UnityEngine.Profiling;

public enum MemoryUnit { MB = 2, GB = 3 }

public static class MemoryProfiler
{
    private const long HARDWARE_MEGABYTE = 1024L * 1024L;

    private static long getSystemBytes()
    {
        return Math.Max(0, SystemInfo.systemMemorySize) * HARDWARE_MEGABYTE;
    }

    private static long getGraphicsBytes()
    {
        return Math.Max(0, SystemInfo.graphicsMemorySize) * HARDWARE_MEGABYTE;
    }

    public static decimal GetSystemMemory(MemoryUnit unit = MemoryUnit.MB)
    {
        return display(getSystemBytes(), unit);
    }

    public static decimal GetGraphicsMemory(MemoryUnit unit = MemoryUnit.MB)
    {
        return display(getGraphicsBytes(), unit);
    }

    public static decimal GetTotalReservedMemory(MemoryUnit unit = MemoryUnit.MB)
    {
        return display(Profiler.GetTotalReservedMemoryLong(), unit);
    }

    public static decimal GetTotalAllocatedMemory(MemoryUnit unit = MemoryUnit.MB)
    {
        return display(Profiler.GetTotalAllocatedMemoryLong(), unit);
    }

    internal static ResourceMemoryCost Available(ResourceMemoryCost resident, ResourceMemoryCost? limits)
    {
        var hardware = new ResourceMemoryCost(cpuBudget(limits), gpuBudget(limits, out long gpuUsage));
        long cpuUsage = getSystemBytes() > 0 ? Math.Max(0, Profiler.GetTotalAllocatedMemoryLong()) : 0;
        var free = FreeWithinBudgets(hardware, new ResourceMemoryCost(cpuUsage, gpuUsage), resident, limits);
        if (WindowsMemoryMonitor.TryGetAvailableBytes(out long physical))
            free.cpuBytes = Math.Min(free.cpuBytes, reserveHeadroom(physical));
        return free;
    }

    internal static ResourceMemoryCost FreeWithinBudgets(ResourceMemoryCost hardware, ResourceMemoryCost usage,
        ResourceMemoryCost resident, ResourceMemoryCost? limits)
    {
        var ceiling = ResourceMemoryCost.Min(hardware, limits ?? hardware);
        return ResourceMemoryCost.Min(hardware.RemainingAfter(usage), ceiling.RemainingAfter(resident));
    }

    private static long cpuBudget(ResourceMemoryCost? limits)
    {
        return getSystemBytes() > 0 ? reserveHeadroom(getSystemBytes()) : limits?.cpuBytes ?? 0;
    }

    private static long gpuBudget(ResourceMemoryCost? limits, out long usage)
    {
        if (WindowsGraphicsMemory.TryGetBudget(out long budget, out usage)) return reserveHeadroom(budget);
        usage = Math.Max(0, Profiler.GetAllocatedMemoryForGraphicsDriver());
        if (getGraphicsBytes() == 0)
        {
            usage = 0;
            return limits?.gpuBytes ?? 0;
        }
        return usage > 0 ? reserveHeadroom(getGraphicsBytes()) : getGraphicsBytes() / 4;
    }

    private static long reserveHeadroom(long budget)
    {
        return budget - budget / 5;
    }

    private static decimal display(long bytes, MemoryUnit unit)
    {
        return ResourceSize.DisplayValue(bytes, unit == MemoryUnit.GB ? ResourceSize.GB : ResourceSize.MB);
    }
}
