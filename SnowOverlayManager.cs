using System.Diagnostics;
using System.Windows.Media;
using Microsoft.Win32;
using WinSnow.Models;
using WinSnow.Platform;
using Screen = System.Windows.Forms.Screen;

namespace WinSnow;

public sealed class SnowOverlayManager : IDisposable
{
    private readonly AppSettings _settings;
    private readonly WindowTracker _windowTracker = new();
    private readonly List<OverlayWindow> _overlays = [];
    private readonly Stopwatch _frameWatch = Stopwatch.StartNew();

    private volatile IReadOnlyList<WindowLedge> _cachedLedges = Array.Empty<WindowLedge>();
    private CancellationTokenSource? _trackerCts;
    private double _lastTimeSec;
    private bool _running;

    public SnowOverlayManager(AppSettings settings)
    {
        _settings = settings;
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
    }

    public void Start()
    {
        if (_running) return;
        _running = true;
        RebuildOverlays();
        StartWindowTrackerLoop();
        _lastTimeSec = _frameWatch.Elapsed.TotalSeconds;
        CompositionTarget.Rendering += OnRendering;
    }

    private void StartWindowTrackerLoop()
    {
        _trackerCts = new CancellationTokenSource();
        var token = _trackerCts.Token;

        Task.Run(async () =>
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(90));
            while (!token.IsCancellationRequested && await timer.WaitForNextTickAsync(token))
            {
                if (_settings.SettleOnWindows)
                {
                    _cachedLedges = _windowTracker.GetVisibleTopLedges();
                }
                else if (_cachedLedges.Count > 0)
                {
                    _cachedLedges = Array.Empty<WindowLedge>();
                }
            }
        }, token);
    }

    public void RebuildOverlays()
    {
        foreach (var w in _overlays)
            w.Close();
        _overlays.Clear();

        var screens = _settings.MultiMonitor
            ? Screen.AllScreens
            : Screen.PrimaryScreen is { } primary ? [primary] : Screen.AllScreens;

        foreach (var screen in screens)
        {
            var overlay = new OverlayWindow(screen);
            overlay.Show();
            _overlays.Add(overlay);
        }
    }

    public void SpawnSnowball() => GetTargetOverlay()?.SpawnSnowball();
    public void TryStackSnowballs() => GetTargetOverlay()?.TryStackSnowballs();
    public void SummonSanta() => GetTargetOverlay()?.SummonSanta(_settings.EnableSounds);
    public void SpawnGingerbreadMan() => GetTargetOverlay()?.SpawnGingerbreadMan();
    public void SpawnSnowman(double? scale = null) => GetTargetOverlay()?.SpawnSnowman(null, scale);

    private OverlayWindow? GetTargetOverlay()
    {
        if (_overlays.Count == 0) return null;
        Win32Interop.GetCursorPos(out var cursorPhys);
        var screens = _settings.MultiMonitor
            ? Screen.AllScreens
            : Screen.PrimaryScreen is { } primary ? [primary] : Screen.AllScreens;

        for (int i = 0; i < _overlays.Count && i < screens.Length; i++)
        {
            if (screens[i].Bounds.Contains(cursorPhys.X, cursorPhys.Y))
                return _overlays[i];
        }
        return _overlays[0];
    }

    public void ClearSnowmen()
    {
        foreach (var w in _overlays)
            w.ClearSnowmen();
    }

    public void ClearPiles()
    {
        foreach (var w in _overlays)
            w.ClearPiles();
    }

    public void ClearAll()
    {
        foreach (var w in _overlays)
            w.ClearAll();
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        System.Windows.Application.Current?.Dispatcher.BeginInvoke(RebuildOverlays);
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        double now = _frameWatch.Elapsed.TotalSeconds;
        double dt = now - _lastTimeSec;
        if (dt < 0.004) return; // Cap redundant sub-4ms WPF render passes
        _lastTimeSec = now;

        Win32Interop.GetCursorPos(out var cursorPhys);
        var ledges = _cachedLedges;

        for (int i = 0; i < _overlays.Count; i++)
        {
            _overlays[i].StepAndRender(dt, _settings, ledges, cursorPhys.X, cursorPhys.Y);
        }
    }

    public void Dispose()
    {
        CompositionTarget.Rendering -= OnRendering;
        _trackerCts?.Cancel();
        _trackerCts?.Dispose();
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        foreach (var w in _overlays)
            w.Close();
        _overlays.Clear();
    }
}
