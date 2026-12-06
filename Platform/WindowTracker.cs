using System.Diagnostics;
using System.Runtime.InteropServices;

namespace WinSnow.Platform;

public readonly record struct WindowLedge(IntPtr Handle, int Left, int Right, int Top);

public sealed class WindowTracker
{
    private static readonly HashSet<string> IgnoredClasses = new(StringComparer.Ordinal)
    {
        "Progman",
        "WorkerW",
        "Shell_TrayWnd",
        "Shell_SecondaryTrayWnd",
        "NotifyIconOverflowWindow",
        "Windows.UI.Core.CoreWindow",
        "ApplicationFrameWindow"
    };

    private readonly uint _currentPid = (uint)Environment.ProcessId;

    public List<WindowLedge> GetVisibleTopLedges()
    {
        var occluders = new List<Win32Interop.RECT>(32);
        var ledges = new List<WindowLedge>(32);
        var classBuf = new char[128];

        Win32Interop.EnumWindows((hWnd, _) =>
        {
            if (!Win32Interop.IsWindowVisible(hWnd) || Win32Interop.IsIconic(hWnd))
                return true;

            Win32Interop.GetWindowThreadProcessId(hWnd, out uint pid);
            if (pid == _currentPid)
                return true;

            int exStyle = Win32Interop.GetWindowLong(hWnd, Win32Interop.GWL_EXSTYLE);
            if ((exStyle & Win32Interop.WS_EX_TOOLWINDOW) != 0)
                return true;

            if (Win32Interop.DwmGetWindowAttribute(hWnd, Win32Interop.DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0)
                return true;

            int len = Win32Interop.GetClassName(hWnd, classBuf, classBuf.Length);
            if (len > 0)
            {
                var cls = new string(classBuf, 0, len);
                if (IgnoredClasses.Contains(cls))
                    return true;
            }

            Win32Interop.RECT rect;
            if (Win32Interop.DwmGetWindowAttribute(hWnd, Win32Interop.DWMWA_EXTENDED_FRAME_BOUNDS, out rect, Marshal.SizeOf<Win32Interop.RECT>()) != 0)
            {
                if (!Win32Interop.GetWindowRect(hWnd, out rect))
                    return true;
            }

            if (rect.Width < 80 || rect.Height < 40)
                return true;

            // Compute unoccluded horizontal segments along the top edge (rect.Top)
            var segments = SubtractOccluders(rect.Left + 6, rect.Right - 6, rect.Top, occluders);
            foreach (var (segLeft, segRight) in segments)
            {
                if (segRight - segLeft >= 24)
                {
                    ledges.Add(new WindowLedge(hWnd, segLeft, segRight, rect.Top));
                }
            }

            occluders.Add(rect);
            return true;
        }, IntPtr.Zero);

        return ledges;
    }

    private static List<(int Left, int Right)> SubtractOccluders(int left, int right, int y, List<Win32Interop.RECT> occluders)
    {
        var current = new List<(int Left, int Right)> { (left, right) };

        foreach (var occ in occluders)
        {
            if (y < occ.Top || y > occ.Bottom)
                continue;

            var next = new List<(int Left, int Right)>(current.Count);
            foreach (var seg in current)
            {
                if (occ.Right <= seg.Left || occ.Left >= seg.Right)
                {
                    next.Add(seg);
                    continue;
                }

                if (occ.Left > seg.Left)
                    next.Add((seg.Left, occ.Left));

                if (occ.Right < seg.Right)
                    next.Add((occ.Right, seg.Right));
            }
            current = next;
            if (current.Count == 0)
                break;
        }

        return current;
    }
}
