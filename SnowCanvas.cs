using System.Windows;
using System.Windows.Media;
using WinSnow.Simulation;
using Color = System.Windows.Media.Color;
using Point = System.Windows.Point;

namespace WinSnow;

public sealed class SnowCanvas : FrameworkElement
{
    private readonly SnowSimulation _simulation;
    private IReadOnlyList<LocalLedge> _ledges = Array.Empty<LocalLedge>();

    private static readonly System.Windows.Media.Brush SnowPileBrush;
    private static readonly System.Windows.Media.Brush SnowmanBodyBrush;
    private static readonly System.Windows.Media.Pen SnowmanOutlinePen;
    private static readonly System.Windows.Media.Brush CoalBrush;
    private static readonly System.Windows.Media.Brush CarrotBrush;
    private static readonly System.Windows.Media.Brush HatBrush;
    private static readonly System.Windows.Media.Pen StickArmPen;
    private static readonly System.Windows.Media.Brush[] ScarfBrushes;
    private static readonly System.Windows.Media.Brush[] FlakeBrushes;

    static SnowCanvas()
    {
        var pileBrush = new SolidColorBrush(Color.FromArgb(235, 245, 250, 255));
        pileBrush.Freeze();
        SnowPileBrush = pileBrush;

        var bodyBrush = new SolidColorBrush(Color.FromArgb(250, 248, 252, 255));
        bodyBrush.Freeze();
        SnowmanBodyBrush = bodyBrush;

        var outlinePen = new System.Windows.Media.Pen(new SolidColorBrush(Color.FromArgb(140, 185, 210, 235)), 1.2);
        outlinePen.Freeze();
        SnowmanOutlinePen = outlinePen;

        var coal = new SolidColorBrush(Color.FromRgb(30, 36, 48));
        coal.Freeze();
        CoalBrush = coal;

        var carrot = new SolidColorBrush(Color.FromRgb(249, 115, 22));
        carrot.Freeze();
        CarrotBrush = carrot;

        var hat = new SolidColorBrush(Color.FromRgb(28, 32, 42));
        hat.Freeze();
        HatBrush = hat;

        var stickPen = new System.Windows.Media.Pen(new SolidColorBrush(Color.FromRgb(120, 72, 40)), 2.2)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        stickPen.Freeze();
        StickArmPen = stickPen;

        ScarfBrushes =
        [
            FreezeBrush(Color.FromRgb(220, 38, 38)),   // Red
            FreezeBrush(Color.FromRgb(37, 99, 235)),   // Blue
            FreezeBrush(Color.FromRgb(22, 163, 74))    // Green
        ];

        FlakeBrushes = new System.Windows.Media.Brush[10];
        for (int i = 0; i < FlakeBrushes.Length; i++)
        {
            byte alpha = (byte)(35 + i * 24);
            FlakeBrushes[i] = FreezeBrush(Color.FromArgb(alpha, 255, 255, 255));
        }
    }

    private static SolidColorBrush FreezeBrush(Color c)
    {
        var b = new SolidColorBrush(c);
        b.Freeze();
        return b;
    }

    public SnowCanvas(SnowSimulation simulation)
    {
        _simulation = simulation;
        IsHitTestVisible = false;
    }

    public void UpdateFrame(IReadOnlyList<LocalLedge> ledges)
    {
        _ledges = ledges;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        // 1. Render bottom snow pile
        DrawPileSegment(
            dc,
            0,
            _simulation.PileBaselineY,
            _simulation.BottomPile,
            0,
            _simulation.BottomPile.Length - 1);

        // 2. Render snow drifts on visible window top edges
        foreach (var seg in _simulation.GetVisibleWindowDriftSegments(_ledges))
        {
            DrawPileSegment(dc, seg.StartX, seg.TopY, seg.Heights, seg.StartBucket, seg.EndBucket);
        }

        // 3. Render snowmen sitting on the bottom snow pile
        var snowmen = _simulation.Snowmen;
        for (int i = 0; i < snowmen.Count; i++)
        {
            DrawSnowman(dc, snowmen[i]);
        }

        // 4. Render falling & flung snowflakes
        var flakes = _simulation.Flakes;
        for (int i = 0; i < flakes.Count; i++)
        {
            var f = flakes[i];
            int idx = Math.Clamp((int)(f.Opacity * (FlakeBrushes.Length - 1)), 0, FlakeBrushes.Length - 1);
            dc.DrawEllipse(FlakeBrushes[idx], null, new Point(f.X, f.Y), f.Radius, f.Radius);
        }
    }

    private static void DrawPileSegment(
        DrawingContext dc,
        double originX,
        double baselineY,
        double[] heights,
        int startBucket,
        int endBucket)
    {
        if (heights.Length == 0 || endBucket <= startBucket)
            return;

        // Quick check if there is any snow at all in this segment
        bool anySnow = false;
        for (int b = startBucket; b <= endBucket; b++)
        {
            if (heights[b] > 0.25)
            {
                anySnow = true;
                break;
            }
        }
        if (!anySnow) return;

        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            double x0 = originX + startBucket * SnowSimulation.BucketWidth;
            double xEnd = originX + (endBucket + 1) * SnowSimulation.BucketWidth;

            ctx.BeginFigure(new Point(x0, baselineY), isFilled: true, isClosed: true);

            for (int b = startBucket; b <= endBucket; b++)
            {
                double x = originX + b * SnowSimulation.BucketWidth + SnowSimulation.BucketWidth * 0.5;
                double y = baselineY - heights[b];
                ctx.LineTo(new Point(x, y), isStroked: false, isSmoothJoin: true);
            }

            ctx.LineTo(new Point(xEnd, baselineY), isStroked: false, isSmoothJoin: false);
        }
        geo.Freeze();
        dc.DrawGeometry(SnowPileBrush, null, geo);
    }

    private static void DrawSnowman(DrawingContext dc, Snowman s)
    {
        double sc = s.Scale;
        double waddleHop = s.HopPhase > 0 ? Math.Abs(Math.Sin(s.HopPhase)) * 3.0 * sc : 0;
        double baseY = s.Y - waddleHop;
        double angleDeg = s.TiltAngle * (180.0 / Math.PI);
        dc.PushTransform(new RotateTransform(angleDeg, s.X, baseY));

        double rBot = 17.0 * sc;
        double rMid = 12.5 * sc;
        double rHead = 9.0 * sc;

        double yBot = baseY - rBot * 0.85;
        double yMid = yBot - rBot * 0.82 - rMid * 0.78;
        double yHead = yMid - rMid * 0.80 - rHead * 0.78;

        // Stick arms (right arm waves when WaveTimer > 0)
        dc.DrawLine(StickArmPen, new Point(s.X - rMid * 0.8, yMid - 2 * sc), new Point(s.X - rMid * 1.9, yMid - 10 * sc));
        if (s.WaveTimer > 0)
        {
            double waveOffset = Math.Sin(s.WaveTimer * 16.0) * 6.0 * sc;
            dc.DrawLine(StickArmPen, new Point(s.X + rMid * 0.8, yMid - 2 * sc), new Point(s.X + rMid * 1.85, yMid - 16 * sc + waveOffset));
        }
        else
        {
            dc.DrawLine(StickArmPen, new Point(s.X + rMid * 0.8, yMid - 2 * sc), new Point(s.X + rMid * 1.9, yMid - 10 * sc));
        }

        // 3 stacked snowballs
        dc.DrawEllipse(SnowmanBodyBrush, SnowmanOutlinePen, new Point(s.X, yBot), rBot, rBot * 0.92);
        dc.DrawEllipse(SnowmanBodyBrush, SnowmanOutlinePen, new Point(s.X, yMid), rMid, rMid * 0.94);
        dc.DrawEllipse(SnowmanBodyBrush, SnowmanOutlinePen, new Point(s.X, yHead), rHead, rHead);

        // Coal buttons
        dc.DrawEllipse(CoalBrush, null, new Point(s.X, yMid - 3 * sc), 1.6 * sc, 1.6 * sc);
        dc.DrawEllipse(CoalBrush, null, new Point(s.X, yMid + 3 * sc), 1.6 * sc, 1.6 * sc);

        // Scarf
        var scarfBrush = ScarfBrushes[s.ScarfVariant % ScarfBrushes.Length];
        double neckY = yHead + rHead * 0.72;
        dc.DrawRoundedRectangle(scarfBrush, null, new Rect(s.X - rHead * 0.95, neckY - 2.2 * sc, rHead * 1.9, 4.4 * sc), 2 * sc, 2 * sc);
        dc.DrawRoundedRectangle(scarfBrush, null, new Rect(s.X + rHead * 0.25, neckY, 3.8 * sc, 11 * sc), 1.5 * sc, 1.5 * sc);

        // Coal eyes (blink + look toward cursor)
        double lx = s.LookX * 1.4 * sc;
        double ly = s.LookY * 1.1 * sc;
        if (s.BlinkTimer < 0)
        {
            var blinkPen = new System.Windows.Media.Pen(CoalBrush, 1.4 * sc);
            dc.DrawLine(blinkPen, new Point(s.X - 4.5 * sc + lx, yHead - 2.2 * sc + ly), new Point(s.X - 1.8 * sc + lx, yHead - 2.2 * sc + ly));
            dc.DrawLine(blinkPen, new Point(s.X + 1.8 * sc + lx, yHead - 2.2 * sc + ly), new Point(s.X + 4.5 * sc + lx, yHead - 2.2 * sc + ly));
        }
        else
        {
            dc.DrawEllipse(CoalBrush, null, new Point(s.X - 3.2 * sc + lx, yHead - 2.2 * sc + ly), 1.3 * sc, 1.3 * sc);
            dc.DrawEllipse(CoalBrush, null, new Point(s.X + 3.2 * sc + lx, yHead - 2.2 * sc + ly), 1.3 * sc, 1.3 * sc);
        }

        // Carrot nose
        var noseGeo = new StreamGeometry();
        using (var ctx = noseGeo.Open())
        {
            ctx.BeginFigure(new Point(s.X + lx * 0.4, yHead - 0.5 * sc), true, true);
            ctx.LineTo(new Point(s.X + lx * 0.4 + 7.5 * sc, yHead + 1.0 * sc), false, false);
            ctx.LineTo(new Point(s.X + lx * 0.4, yHead + 2.2 * sc), false, false);
        }
        noseGeo.Freeze();
        dc.DrawGeometry(CarrotBrush, null, noseGeo);

        // Top hat
        double hatBaseY = yHead - rHead * 0.82;
        dc.DrawRoundedRectangle(HatBrush, null, new Rect(s.X - 10.5 * sc, hatBaseY - 2.5 * sc, 21 * sc, 3.2 * sc), 1.2 * sc, 1.2 * sc);
        dc.DrawRoundedRectangle(HatBrush, null, new Rect(s.X - 6.8 * sc, hatBaseY - 13 * sc, 13.6 * sc, 11 * sc), 1.5 * sc, 1.5 * sc);
        dc.DrawRectangle(scarfBrush, null, new Rect(s.X - 6.8 * sc, hatBaseY - 4.5 * sc, 13.6 * sc, 2.2 * sc));

        // Snow dusting on top of hat
        if (s.HatSnow > 0.3)
        {
            double snowH = Math.Min(3.8, s.HatSnow) * sc;
            dc.DrawRoundedRectangle(SnowPileBrush, null, new Rect(s.X - 6.5 * sc, hatBaseY - 13 * sc - snowH * 0.6, 13.0 * sc, snowH), snowH * 0.5, snowH * 0.5);
        }

        dc.Pop();
    }
}
