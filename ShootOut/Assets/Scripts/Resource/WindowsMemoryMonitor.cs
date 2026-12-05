using System;
using System.Runtime.InteropServices;
using ResourceMetadataTool;

public static class WindowsMemoryMonitor
{
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
    [StructLayout(LayoutKind.Sequential)]
    private struct Status
    {
        public uint length, load;
        public ulong physical, available, pageFile, freePageFile, virtualSize, freeVirtual, extendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true, EntryPoint = "GlobalMemoryStatusEx")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool getGlobalMemoryStatus(ref Status status);

    private static bool query(out Status status)
    {
        status = new Status { length = (uint)Marshal.SizeOf<Status>() };
        return getGlobalMemoryStatus(ref status);
    }
#endif

    internal static bool TryGetAvailableBytes(out long bytes)
    {
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
        if (query(out var status))
        {
            bytes = (long)Math.Min(status.available, (ulong)long.MaxValue);
            return true;
        }
#endif
        bytes = 0;
        return false;
    }

    public static (float availableMB, uint usagePercent) GetSystemMemoryStatus()
    {
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
        if (query(out var status)) return ((float)ResourceSize.DisplayValue((long)status.available, ResourceSize.MB), status.load);
#endif
        return default;
    }
}
