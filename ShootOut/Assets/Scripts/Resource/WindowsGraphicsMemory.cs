using System;
using System.Runtime.InteropServices;
using UnityEngine;

internal static class WindowsGraphicsMemory
{
    internal static bool TryGetBudget(out long budget, out long used)
    {
        budget = used = 0;
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
        if (!activeAdapter.Value.HasValue) return false;
        var adapter = new OpenAdapter { id = activeAdapter.Value.Value };
        if (openAdapterFromLuid(ref adapter) != 0) return false;
        try
        {
            var info = new VideoMemory { adapter = adapter.handle };
            if (queryVideoMemoryInfo(ref info) != 0 || info.budget == 0) return false;
            budget = (long)Math.Min(info.budget, (ulong)long.MaxValue);
            used = (long)Math.Min(info.usage, (ulong)long.MaxValue);
            return true;
        }
        finally { closeAdapter(ref adapter.handle); }
#else
        return false;
#endif
    }

#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
    // LUID identifies the Windows adapter. Handles are opened only for the duration of a query.
    private static readonly Lazy<AdapterId?> activeAdapter = new(findActiveAdapter);
    private const int MAX_ADAPTERS = 16;
    private const int PHYSICAL_ADAPTER_DEVICE_IDS = 31;

    private static AdapterId? findActiveAdapter()
    {
        if (SystemInfo.graphicsDeviceID == 0) return null;
        var adapters = new AdapterList { count = MAX_ADAPTERS, entries = new Adapter[MAX_ADAPTERS] };
        if (enumAdapters(ref adapters) != 0) return null;
        try
        {
            AdapterId? match = null;
            for (int i = 0; i < adapters.count; i++)
            {
                var current = adapters.entries[i];
                if (!matchesUnityDevice(current.handle)) continue;
                if (match.HasValue) return null;
                match = current.id;
            }
            return match;
        }
        finally
        {
            for (int i = 0; i < adapters.count; i++) closeAdapter(ref adapters.entries[i].handle);
        }
    }

    private static bool matchesUnityDevice(uint handle)
    {
        int size = Marshal.SizeOf<DeviceIds>();
        IntPtr buffer = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(default(DeviceIds), buffer, false);
            var query = new AdapterQuery { handle = handle, type = PHYSICAL_ADAPTER_DEVICE_IDS, data = buffer, size = size };
            if (queryAdapterInfo(ref query) != 0) return false;
            var device = Marshal.PtrToStructure<DeviceIds>(buffer);
            return device.vendor == SystemInfo.graphicsDeviceVendorID && device.device == SystemInfo.graphicsDeviceID;
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    // These layouts follow the Windows SDK d3dkmthk.h structures for physical node 0 in the local segment.
    [StructLayout(LayoutKind.Sequential)] private struct AdapterId { internal uint low; internal int high; }
    [StructLayout(LayoutKind.Sequential)] private struct Adapter { internal uint handle; internal AdapterId id; internal uint sources; internal int precise; }
    [StructLayout(LayoutKind.Sequential)] private struct OpenAdapter { internal AdapterId id; internal uint handle; }

    [StructLayout(LayoutKind.Sequential)]
    private struct AdapterList
    {
        internal int count;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = MAX_ADAPTERS)] internal Adapter[] entries;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DeviceIds
    {
        internal uint node, vendor, device, subVendor, subSystem, revision, busType;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AdapterQuery
    {
        internal uint handle;
        internal int type;
        internal IntPtr data;
        internal int size;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct VideoMemory
    {
        internal IntPtr process;
        internal uint adapter, segment;
        internal ulong budget, usage, reservation, availableForReservation;
        internal uint node;
    }

    [DllImport("gdi32.dll", EntryPoint = "D3DKMTEnumAdapters")] private static extern int enumAdapters(ref AdapterList adapters);

    [DllImport("gdi32.dll", EntryPoint = "D3DKMTOpenAdapterFromLuid")] private static extern int openAdapterFromLuid(ref OpenAdapter adapter);

    [DllImport("gdi32.dll", EntryPoint = "D3DKMTCloseAdapter")] private static extern int closeAdapter(ref uint handle);

    [DllImport("gdi32.dll", EntryPoint = "D3DKMTQueryAdapterInfo")] private static extern int queryAdapterInfo(ref AdapterQuery query);

    [DllImport("gdi32.dll", EntryPoint = "D3DKMTQueryVideoMemoryInfo")] private static extern int queryVideoMemoryInfo(ref VideoMemory memory);
#endif
}
