using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using WinSnow.Models;

namespace WinSnow.Services;

public sealed class TrayService : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _toggleItem;
    private readonly AppSettings _settings;

    public event Action? ToggleSnowRequested;
    public event Action? RollSnowballRequested;
    public event Action? StackSnowballsRequested;
    public event Action? BuildSnowmanRequested;
    public event Action? BuildStrongSnowmanRequested;
    public event Action? SummonSantaRequested;
    public event Action? SpawnGingerbreadRequested;
    public event Action? ClearSnowmenRequested;
    public event Action? ClearPilesRequested;
    public event Action? OpenSettingsRequested;
    public event Action? ExitRequested;

    public TrayService(AppSettings settings)
    {
        _settings = settings;

        _toggleItem = new ToolStripMenuItem("Enable Snow", null, (_, _) => ToggleSnowRequested?.Invoke())
        {
            Checked = _settings.Enabled
        };

        var menu = new ContextMenuStrip();
        menu.Items.Add(_toggleItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Roll Snowball (Push 3 Together)", null, (_, _) => RollSnowballRequested?.Invoke()));
        menu.Items.Add(new ToolStripMenuItem("Stack 3 Snowballs -> Snowman", null, (_, _) => StackSnowballsRequested?.Invoke()));
        menu.Items.Add(new ToolStripMenuItem("Build Snowman", null, (_, _) => BuildSnowmanRequested?.Invoke()));
        menu.Items.Add(new ToolStripMenuItem("Build Stronger Snowman", null, (_, _) => BuildStrongSnowmanRequested?.Invoke()));
        menu.Items.Add(new ToolStripMenuItem("Summon Santa & Reindeer", null, (_, _) => SummonSantaRequested?.Invoke()));
        menu.Items.Add(new ToolStripMenuItem("Add Gingerbread Man", null, (_, _) => SpawnGingerbreadRequested?.Invoke()));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Clear Snowmen", null, (_, _) => ClearSnowmenRequested?.Invoke()));
        menu.Items.Add(new ToolStripMenuItem("Clear Snow (Snowplow Windows & Taskbar)", null, (_, _) => ClearPilesRequested?.Invoke()));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Settings...", null, (_, _) => OpenSettingsRequested?.Invoke()));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Exit", null, (_, _) => ExitRequested?.Invoke()));

        _notifyIcon = new NotifyIcon
        {
            Icon = CreateSnowflakeIcon(),
            Text = "WinSnow",
            ContextMenuStrip = menu,
            Visible = true
        };
        _notifyIcon.DoubleClick += (_, _) => OpenSettingsRequested?.Invoke();
    }

    public void RefreshState()
    {
        _toggleItem.Checked = _settings.Enabled;
        _notifyIcon.Text = _settings.Enabled ? "WinSnow (On)" : "WinSnow (Paused)";
    }

    private static Icon CreateSnowflakeIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        using var bgBrush = new SolidBrush(Color.FromArgb(230, 28, 42, 68));
        g.FillEllipse(bgBrush, 1, 1, 30, 30);

        using var pen = new Pen(Color.White, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        float cx = 16f, cy = 16f, r = 9.5f;
        for (int i = 0; i < 6; i++)
        {
            double angle = i * Math.PI / 3.0;
            float x2 = cx + (float)(Math.Cos(angle) * r);
            float y2 = cy + (float)(Math.Sin(angle) * r);
            g.DrawLine(pen, cx, cy, x2, y2);
        }

        return Icon.FromHandle(bmp.GetHicon());
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }
}
