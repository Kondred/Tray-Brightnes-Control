using System.Runtime.InteropServices;

namespace BrightnessControl;

public sealed class MonitorInfo
{
    public nint Handle { get; init; }
    public string Name { get; init; } = "";
    public string DevicePath { get; init; } = "";
    public int MinBrightness { get; init; }
    public int MaxBrightness { get; init; }
    public int CurrentBrightness { get; set; }
    public bool SupportsDdc { get; init; }
}

public static class MonitorApi
{
    private const int MONITOR_DEFAULTTONULL = 0;
    private const int MONITOR_DEFAULTTOPRIMARY = 1;
    private const int MONITOR_DEFAULTTONEAREST = 2;

    private const byte MC_VCP_BRIGHTNESS = 0x10;

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(nint hdc, nint lprcClip, MonitorEnumDelegate lpfnEnum, nint dwData);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetMonitorInfo(nint hMonitor, ref MONITORINFOEX lpmi);

    [DllImport("dxva2.dll")]
    private static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(nint hMonitor, out uint pdwNumberOfPhysicalMonitors);

    [DllImport("dxva2.dll")]
    private static extern bool GetPhysicalMonitorsFromHMONITOR(nint hMonitor, uint dwPhysicalMonitorArraySize, [Out] PHYSICAL_MONITOR[] pPhysicalMonitorArray);

    [DllImport("dxva2.dll")]
    private static extern bool GetMonitorBrightness(nint hMonitor, out uint pdwMinimumBrightness, out uint pdwCurrentBrightness, out uint pdwMaximumBrightness);

    [DllImport("dxva2.dll")]
    private static extern bool SetMonitorBrightness(nint hMonitor, uint dwNewBrightness);

    [DllImport("dxva2.dll")]
    private static extern bool GetVCPFeatureAndVCPFeatureReply(nint hMonitor, byte bVCPCode, out uint pvct, out uint pdwCurrentValue, out uint pdwMaximumValue);

    [DllImport("dxva2.dll")]
    private static extern bool SetVCPFeature(nint hMonitor, byte bVCPCode, uint dwNewValue);

    [DllImport("dxva2.dll")]
    private static extern bool DestroyPhysicalMonitor(nint hMonitor);

    private delegate bool MonitorEnumDelegate(nint hMonitor, nint hdcMonitor, ref RECT lprcMonitor, nint dwData);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MONITORINFOEX
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string szDevice;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct PHYSICAL_MONITOR
    {
        public nint hPhysicalMonitor;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szPhysicalMonitorDescription;
    }

    public static List<MonitorInfo> GetMonitors()
    {
        var monitors = new List<MonitorInfo>();

        EnumDisplayMonitors(nint.Zero, nint.Zero, (nint hMonitor, nint hdcMonitor, ref RECT lprcMonitor, nint dwData) =>
        {
            var info = new MONITORINFOEX { cbSize = Marshal.SizeOf<MONITORINFOEX>() };
            GetMonitorInfo(hMonitor, ref info);

            if (!GetNumberOfPhysicalMonitorsFromHMONITOR(hMonitor, out uint count) || count == 0)
                return true;

            var physical = new PHYSICAL_MONITOR[count];
            if (!GetPhysicalMonitorsFromHMONITOR(hMonitor, count, physical))
                return true;

            for (int i = 0; i < count; i++)
            {
                var pm = physical[i];
                bool supportsDdc = false;
                int min = 0, max = 100, current = 50;

                if (GetMonitorBrightness(pm.hPhysicalMonitor, out uint minB, out uint curB, out uint maxB))
                {
                    supportsDdc = true;
                    min = (int)minB;
                    max = (int)maxB;
                    current = (int)curB;
                }
                else if (GetVCPFeatureAndVCPFeatureReply(pm.hPhysicalMonitor, MC_VCP_BRIGHTNESS, out _, out uint vcpCur, out uint vcpMax))
                {
                    supportsDdc = true;
                    min = 0;
                    max = (int)vcpMax;
                    current = (int)vcpCur;
                }

                string name = !string.IsNullOrWhiteSpace(pm.szPhysicalMonitorDescription)
                    ? pm.szPhysicalMonitorDescription
                    : info.szDevice;

                monitors.Add(new MonitorInfo
                {
                    Handle = pm.hPhysicalMonitor,
                    Name = name,
                    DevicePath = info.szDevice,
                    MinBrightness = min,
                    MaxBrightness = max,
                    CurrentBrightness = current,
                    SupportsDdc = supportsDdc
                });
            }

            return true;
        }, nint.Zero);

        return monitors;
    }

    public static bool SetBrightness(MonitorInfo monitor, int value)
    {
        value = Math.Clamp(value, monitor.MinBrightness, monitor.MaxBrightness);

        if (SetMonitorBrightness(monitor.Handle, (uint)value))
        {
            monitor.CurrentBrightness = value;
            return true;
        }

        if (SetVCPFeature(monitor.Handle, MC_VCP_BRIGHTNESS, (uint)value))
        {
            monitor.CurrentBrightness = value;
            return true;
        }

        return false;
    }

    public static int GetBrightnessPercent(MonitorInfo monitor)
    {
        if (monitor.MaxBrightness == monitor.MinBrightness) return 100;
        return (int)Math.Round(100.0 * (monitor.CurrentBrightness - monitor.MinBrightness) / (monitor.MaxBrightness - monitor.MinBrightness));
    }

    public static int PercentToValue(MonitorInfo monitor, int percent)
    {
        percent = Math.Clamp(percent, 0, 100);
        return monitor.MinBrightness + (int)Math.Round((monitor.MaxBrightness - monitor.MinBrightness) * percent / 100.0);
    }

    public static void Cleanup(IEnumerable<MonitorInfo> monitors)
    {
        foreach (var m in monitors)
        {
            if (m.Handle != nint.Zero)
                DestroyPhysicalMonitor(m.Handle);
        }
    }
}
