using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;

namespace MikuDesk
{
    // Screen coordinates in this class are physical pixels. The host is PerMonitorV2 aware.
    internal static class Desktop
    {
        const int GWL_EXSTYLE = -20;
        const int WS_EX_TOOLWINDOW = 0x80, WS_EX_APPWINDOW = 0x40000;
        const int WS_EX_NOACTIVATE = 0x08000000, WS_EX_TRANSPARENT = 0x20;
        const int WM_MOUSEACTIVATE = 0x21, MA_NOACTIVATE = 3;
        const uint SWP_NOSIZE = 1, SWP_NOMOVE = 2, SWP_NOZORDER = 4;
        const uint SWP_NOACTIVATE = 0x10, SWP_FRAMECHANGED = 0x20, SWP_NOOWNERZORDER = 0x200;
        const uint Preserve = SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_NOOWNERZORDER;
        const uint Nearest = 2;

        [StructLayout(LayoutKind.Sequential)]
        struct XY { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)]
        struct Box { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)]
        struct MonitorInfo { public int Size; public Box Bounds, Work; public uint Flags; }

        [DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr hwnd, int index);
        [DllImport("user32.dll", SetLastError = true)] static extern int SetWindowLongW(IntPtr hwnd, int index, int value);
        [DllImport("user32.dll", SetLastError = true)] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] static extern bool GetCursorPos(out XY pt);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(XY pt);
        internal static bool PointerOnPet(Window pet){
            XY point;
            return GetCursorPos(out point)&&WindowFromPoint(point)==Handle(pet);
        }
        [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(XY pt, uint flags);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
        [DllImport("user32.dll")] static extern bool GetMonitorInfoW(IntPtr monitor, ref MonitorInfo info);
        [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint x, out uint y);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd, StringBuilder name, int max);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr hwnd, out Box rect);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hwnd, ref XY pt);

        static IntPtr Handle(Window w) { return new WindowInteropHelper(w).Handle; }

        static IntPtr MouseActivate(IntPtr hwnd, int msg, IntPtr wp, IntPtr lp, ref bool handled)
        {
            if (msg != WM_MOUSEACTIVATE) return IntPtr.Zero;
            handled = true;
            return new IntPtr(MA_NOACTIVATE); // Deliver the click while keeping the user's app active.
        }

        static void ApplyStyle(IntPtr hwnd, int style)
        {
            // Only the requested flags change. WPF owns WS_EX_LAYERED and per-pixel opacity.
            if (GetWindowLongW(hwnd, GWL_EXSTYLE) == style) return;
            SetWindowLongW(hwnd, GWL_EXSTYLE, style);
            if (GetWindowLongW(hwnd, GWL_EXSTYLE) != style) throw new Win32Exception(Marshal.GetLastWin32Error());
            if (!SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, Preserve | SWP_NOMOVE | SWP_FRAMECHANGED))
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        // Call once per pet window in SourceInitialized.
        internal static void Attach(Window w)
        {
            w.ShowActivated = false;
            w.ShowInTaskbar = false;
            IntPtr hwnd = Handle(w);
            HwndSource source = HwndSource.FromHwnd(hwnd);
            if (source == null) throw new InvalidOperationException("Attach after SourceInitialized.");
            source.AddHook(MouseActivate);
            int style = GetWindowLongW(hwnd, GWL_EXSTYLE);
            ApplyStyle(hwnd, (style | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE) & ~WS_EX_APPWINDOW);
        }

        internal static void SetPassThrough(Window w, bool on)
        {
            IntPtr hwnd = Handle(w);
            if (hwnd == IntPtr.Zero) return;
            int style = GetWindowLongW(hwnd, GWL_EXSTYLE);
            ApplyStyle(hwnd, on ? style | WS_EX_TRANSPARENT : style & ~WS_EX_TRANSPARENT);
        }

        internal static void PlacePixels(Window w, int x, int y)
        {
            IntPtr hwnd = Handle(w);
            if (hwnd != IntPtr.Zero && !SetWindowPos(hwnd, IntPtr.Zero, x, y, 0, 0, Preserve))
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        [ThreadStatic] static Point lastCursor;

        internal static Point GetCursorPixels()
        {
            XY p;
            // The secure desktop can temporarily deny access while a drag is in progress.
            if (GetCursorPos(out p)) lastCursor = new Point(p.X, p.Y);
            return lastCursor;
        }

        static IntPtr MonitorAt(double x, double y)
        {
            return MonitorFromPoint(new XY { X = (int)Math.Round(x), Y = (int)Math.Round(y) }, Nearest);
        }

        internal static Rect WorkAreaAt(double screenPixelX, double screenPixelY)
        {
            MonitorInfo m = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
            if (GetMonitorInfoW(MonitorAt(screenPixelX, screenPixelY), ref m))
                return new Rect(m.Work.Left, m.Work.Top, m.Work.Right - m.Work.Left, m.Work.Bottom - m.Work.Top);
            return new Rect(0, 0, GetSystemMetrics(0), GetSystemMetrics(1));
        }

        internal static double ScaleAt(double screenPixelX, double screenPixelY)
        {
            try
            {
                uint x, y;
                if (GetDpiForMonitor(MonitorAt(screenPixelX, screenPixelY), 0, out x, out y) == 0 && x > 0)
                    return x / 96.0;
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
            double width = SystemParameters.PrimaryScreenWidth;
            return width > 0 ? GetSystemMetrics(0) / width : 1.0;
        }

        internal static bool IsOtherFullscreen(Window w)
        {
            IntPtr pet = Handle(w), front = GetForegroundWindow();
            if (pet == IntPtr.Zero || front == IntPtr.Zero || !IsWindowVisible(front) || IsIconic(front)) return false;
            uint pid;
            if (GetWindowThreadProcessId(front, out pid) == 0 || pid == GetCurrentProcessId()) return false;
            StringBuilder cls = new StringBuilder(128);
            GetClassName(front, cls, cls.Capacity);
            switch (cls.ToString())
            {
                case "Progman": case "WorkerW": case "Shell_TrayWnd": case "Shell_SecondaryTrayWnd": return false;
            }
            // Check the client area, so an ordinary maximized editor with a title bar doesn't count.
            MonitorInfo m = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
            Box r;
            XY origin = new XY();
            if (!GetMonitorInfoW(MonitorFromWindow(pet, Nearest), ref m) ||
                !GetClientRect(front, out r) || !ClientToScreen(front, ref origin)) return false;
            return origin.X <= m.Bounds.Left + 1 && origin.Y <= m.Bounds.Top + 1
                && origin.X + r.Right >= m.Bounds.Right - 1 && origin.Y + r.Bottom >= m.Bounds.Bottom - 1;
        }
    }
}
