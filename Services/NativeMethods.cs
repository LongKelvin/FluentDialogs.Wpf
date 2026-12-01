using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace FluentDialogs.Services;

internal static class NativeMethods
{
    private const uint MONITOR_DEFAULTTONEAREST = 2;

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

    /// <summary>
    /// Returns the work area (screen minus taskbar), in device-independent pixels, of the monitor
    /// showing <paramref name="reference"/>. Falls back to the primary work area.
    /// </summary>
    public static Rect GetWorkArea(Window? reference)
    {
        try
        {
            if (reference != null)
            {
                var hwnd = new WindowInteropHelper(reference).Handle;
                if (hwnd != IntPtr.Zero)
                {
                    var monitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
                    var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
                    if (monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref info))
                    {
                        var dpi = VisualTreeHelper.GetDpi(reference);
                        return new Rect(
                            info.rcWork.Left / dpi.DpiScaleX,
                            info.rcWork.Top / dpi.DpiScaleY,
                            (info.rcWork.Right - info.rcWork.Left) / dpi.DpiScaleX,
                            (info.rcWork.Bottom - info.rcWork.Top) / dpi.DpiScaleY);
                    }
                }
            }
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or InvalidOperationException)
        {
            // Fall through to the primary monitor.
        }

        return SystemParameters.WorkArea;
    }
}
