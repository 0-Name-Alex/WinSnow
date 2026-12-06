using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using WinSnow.Models;
using WinSnow.Platform;
using WinSnow.Simulation;
using Screen = System.Windows.Forms.Screen;

namespace WinSnow;

public partial class OverlayWindow : Window
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    private static readonly IntPtr HWND_TOPMOST = new(-1);
    private const uint SWP_NOACTIVATE = 0x0010;

    private readonly Screen _screen;
    private readonly SnowSimulation _simulation = new();
    private readonly SnowCanvas _canvas;
    private readonly List<LocalLedge> _localLedges = new(32);
    private double _dpiX = 1.0;
    private double _dpiY = 1.0;

    public OverlayWindow(Screen screen)
    {
        InitializeComponent();
        _screen = screen;
        _canvas = new SnowCanvas(_simulation);
        Content = _canvas;

        SourceInitialized += OnSourceInitialized;
        DpiChanged += OnDpiChanged;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        Win32Interop.MakeOverlayClickThrough(hwnd);

        var b = _screen.Bounds;
        SetWindowPos(hwnd, HWND_TOPMOST, b.Left, b.Top, b.Width, b.Height, SWP_NOACTIVATE);

        UpdateDpiAndSimulationBounds();
    }

    private void OnDpiChanged(object sender, System.Windows.DpiChangedEventArgs e)
    {
        UpdateDpiAndSimulationBounds();
    }

    private void UpdateDpiAndSimulationBounds()
    {
        var dpi = VisualTreeHelper.GetDpi(this);
        _dpiX = dpi.DpiScaleX > 0 ? dpi.DpiScaleX : 1.0;
        _dpiY = dpi.DpiScaleY > 0 ? dpi.DpiScaleY : 1.0;

        double dipW = _screen.Bounds.Width / _dpiX;
        double dipH = _screen.Bounds.Height / _dpiY;
        double workBottomDip = (_screen.WorkingArea.Bottom - _screen.Bounds.Top) / _dpiY;

        _simulation.Resize(dipW, dipH, workBottomDip);
    }

    public void StepAndRender(
        double dt,
        AppSettings settings,
        IReadOnlyList<WindowLedge> globalLedges,
        int cursorXPhys,
        int cursorYPhys)
    {
        var b = _screen.Bounds;
        _localLedges.Clear();

        if (settings.SettleOnWindows)
        {
            for (int i = 0; i < globalLedges.Count; i++)
            {
                var g = globalLedges[i];
                if (g.Right <= b.Left || g.Left >= b.Right || g.Top < b.Top || g.Top >= b.Bottom)
                    continue;

                double leftDip = (Math.Max(g.Left, b.Left) - b.Left) / _dpiX;
                double rightDip = (Math.Min(g.Right, b.Right) - b.Left) / _dpiX;
                double topDip = (g.Top - b.Top) / _dpiY;

                if (rightDip - leftDip >= 20)
                {
                    _localLedges.Add(new LocalLedge
                    {
                        Handle = g.Handle,
                        Left = leftDip,
                        Right = rightDip,
                        Top = topDip
                    });
                }
            }
        }

        bool cursorOnThis = cursorXPhys >= b.Left && cursorXPhys < b.Right &&
                            cursorYPhys >= b.Top && cursorYPhys < b.Bottom;
        double cursorXDip = (cursorXPhys - b.Left) / _dpiX;
        double cursorYDip = (cursorYPhys - b.Top) / _dpiY;

        _simulation.Update(dt, settings, _localLedges, cursorXDip, cursorYDip, cursorOnThis);
        _canvas.UpdateFrame(_localLedges, settings.EnableCabin, settings.EnableChristmasLights, settings.EnableHangingStar);
    }

    public void SpawnSnowball(double? xDip = null) => _simulation.SpawnSnowball(xDip);
    public bool TryStackSnowballs() => _simulation.TryStackSnowballs();
    public void SummonSanta(bool playSound) => _simulation.SummonSanta(playSound);
    public void SpawnGingerbreadMan(double? xDip = null) => _simulation.SpawnGingerbreadMan(xDip);
    public void SpawnSnowman(double? xDip = null, double? scale = null) => _simulation.SpawnSnowman(xDip, scale);
    public void ClearSnowmen() => _simulation.ClearSnowmen();
    public void ClearPiles() => _simulation.ClearPiles();
    public void ClearAll() => _simulation.ClearAll();
}
