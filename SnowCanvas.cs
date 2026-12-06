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
    private bool _showCabin = true;
    private bool _showLights = true;
    private bool _showStar = true;

    private static readonly System.Windows.Media.Brush SnowPileBrush;
    private static readonly System.Windows.Media.Brush SnowmanBodyBrush;
    private static readonly System.Windows.Media.Pen SnowmanOutlinePen;
    private static readonly System.Windows.Media.Brush CoalBrush;
    private static readonly System.Windows.Media.Brush CarrotBrush;
    private static readonly System.Windows.Media.Brush HatBrush;
    private static readonly System.Windows.Media.Brush BlushBrush;
    private static readonly System.Windows.Media.Brush PlowBodyBrush;
    private static readonly System.Windows.Media.Brush PlowCabWindowBrush;
    private static readonly System.Windows.Media.Brush PlowBladeBrush;
    private static readonly System.Windows.Media.Brush BeaconGlowBrush;
    private static readonly System.Windows.Media.Brush IcicleBrush;
    private static readonly System.Windows.Media.Brush IcicleHighlightBrush;
    private static readonly System.Windows.Media.Brush CabinWallBrush;
    private static readonly System.Windows.Media.Brush CabinRoofBrush;
    private static readonly System.Windows.Media.Brush CabinWindowBrush;
    private static readonly System.Windows.Media.Brush GingerbreadBrush;
    private static readonly System.Windows.Media.Brush IcingBrush;
    private static readonly System.Windows.Media.Brush GoldStarBrush;
    private static readonly System.Windows.Media.Brush GoldStarDarkBrush;
    private static readonly System.Windows.Media.Brush GoldStarHighlightBrush;
    private static readonly System.Windows.Media.Brush GoldGlowBrush;
    private static readonly System.Windows.Media.Brush PineGarlandBrush;
    private static readonly System.Windows.Media.Brush ReindeerBrush;
    private static readonly System.Windows.Media.Brush SleighBrush;
    private static readonly System.Windows.Media.Pen StickArmPen;
    private static readonly System.Windows.Media.Pen PlowRimPen;
    private static readonly System.Windows.Media.Pen WirePen;
    private static readonly System.Windows.Media.Pen GarlandPen;
    private static readonly System.Windows.Media.Pen StarStringPen;
    private static readonly System.Windows.Media.Brush[] ScarfBrushes;
    private static readonly System.Windows.Media.Brush[] LightBrushes;
    private static readonly System.Windows.Media.Brush[] LightGlowBrushes;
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

        BlushBrush = FreezeBrush(Color.FromArgb(145, 251, 113, 133));
        PlowBodyBrush = FreezeBrush(Color.FromRgb(245, 158, 11));
        PlowCabWindowBrush = FreezeBrush(Color.FromRgb(147, 197, 253));
        PlowBladeBrush = FreezeBrush(Color.FromRgb(148, 163, 184));
        BeaconGlowBrush = FreezeBrush(Color.FromArgb(170, 251, 191, 36));
        IcicleBrush = FreezeBrush(Color.FromArgb(190, 196, 235, 255));
        IcicleHighlightBrush = FreezeBrush(Color.FromArgb(220, 240, 250, 255));
        CabinWallBrush = FreezeBrush(Color.FromRgb(120, 74, 42));
        CabinRoofBrush = FreezeBrush(Color.FromRgb(88, 52, 28));
        CabinWindowBrush = FreezeBrush(Color.FromArgb(240, 253, 224, 71));
        GingerbreadBrush = FreezeBrush(Color.FromRgb(180, 105, 50));
        IcingBrush = FreezeBrush(Color.FromRgb(250, 250, 255));
        GoldStarBrush = FreezeBrush(Color.FromRgb(250, 204, 21));
        GoldStarDarkBrush = FreezeBrush(Color.FromRgb(202, 138, 4));
        GoldStarHighlightBrush = FreezeBrush(Color.FromRgb(254, 249, 195));
        GoldGlowBrush = FreezeBrush(Color.FromArgb(110, 253, 224, 71));
        PineGarlandBrush = FreezeBrush(Color.FromArgb(215, 22, 101, 52));
        ReindeerBrush = FreezeBrush(Color.FromRgb(135, 82, 46));
        SleighBrush = FreezeBrush(Color.FromRgb(185, 28, 28));

        var wirePen = new System.Windows.Media.Pen(FreezeBrush(Color.FromArgb(180, 30, 41, 59)), 1.3);
        wirePen.Freeze();
        WirePen = wirePen;

        var garlandPen = new System.Windows.Media.Pen(PineGarlandBrush, 6.5)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round
        };
        garlandPen.Freeze();
        GarlandPen = garlandPen;

        var starStringPen = new System.Windows.Media.Pen(FreezeBrush(Color.FromArgb(200, 253, 224, 71)), 1.4);
        starStringPen.Freeze();
        StarStringPen = starStringPen;

        LightBrushes =
        [
            FreezeBrush(Color.FromRgb(239, 68, 68)),   // Red
            FreezeBrush(Color.FromRgb(34, 197, 94)),   // Green
            FreezeBrush(Color.FromRgb(250, 204, 21)),  // Gold
            FreezeBrush(Color.FromRgb(56, 189, 248)),  // Ice Blue
            FreezeBrush(Color.FromRgb(255, 247, 214))  // Warm White
        ];
        LightGlowBrushes =
        [
            FreezeBrush(Color.FromArgb(85, 239, 68, 68)),
            FreezeBrush(Color.FromArgb(85, 34, 197, 94)),
            FreezeBrush(Color.FromArgb(85, 250, 204, 21)),
            FreezeBrush(Color.FromArgb(85, 56, 189, 248)),
            FreezeBrush(Color.FromArgb(85, 255, 247, 214))
        ];

        var rimPen = new System.Windows.Media.Pen(FreezeBrush(Color.FromRgb(226, 232, 240)), 1.6);
        rimPen.Freeze();
        PlowRimPen = rimPen;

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

    public void UpdateFrame(IReadOnlyList<LocalLedge> ledges, bool showCabin = true, bool showLights = true, bool showStar = true)
    {
        _ledges = ledges;
        _showCabin = showCabin;
        _showLights = showLights;
        _showStar = showStar;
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

        // 2a. Render Christmas tree garland & lights ONLY along top of desktop
        if (_showLights && _simulation.Width > 120)
        {
            DrawDesktopChristmasGarland(dc, _simulation.Width, _simulation.LightTime);
        }

        // 2b. Render cozy glowing snowy cabin on the right side of the taskbar
        if (_showCabin && _simulation.Width > 260)
        {
            DrawCozyCabin(dc, _simulation.Width - 110, _simulation.PileBaselineY);
        }

        // 3. Render snowmen sitting on the bottom snow pile
        var snowmen = _simulation.Snowmen;
        for (int i = 0; i < snowmen.Count; i++)
        {
            DrawSnowman(dc, snowmen[i]);
        }

        // 3b. Render rollable snowballs
        var snowballs = _simulation.Snowballs;
        for (int i = 0; i < snowballs.Count; i++)
        {
            var b = snowballs[i];
            dc.DrawEllipse(SnowmanBodyBrush, SnowmanOutlinePen, new Point(b.X, b.Y), b.Radius, b.Radius);
        }

        // 3c. Render gingerbread men
        var gmen = _simulation.GingerbreadMen;
        for (int i = 0; i < gmen.Count; i++)
        {
            DrawGingerbreadMan(dc, gmen[i]);
        }

        // 4. Render all active snowplow trucks (taskbar + window top edges)
        var plows = _simulation.Plows;
        for (int i = 0; i < plows.Count; i++)
        {
            if (plows[i].Active)
                DrawSnowplow(dc, plows[i]);
        }

        // 4b. Render Santa & Reindeer sleigh + dropping presents
        if (_simulation.Santa.Active)
        {
            DrawSantaSleigh(dc, _simulation.Santa);
        }
        var presents = _simulation.Presents;
        for (int i = 0; i < presents.Count; i++)
        {
            DrawPresent(dc, presents[i]);
        }

        // 4b2. Render Clash-of-Clans-style spell blast rings
        var rings = _simulation.BlastRings;
        for (int i = 0; i < rings.Count; i++)
        {
            DrawBlastRing(dc, rings[i]);
        }

        // 4c. Render interactive hanging star on top side
        if (_showStar && _simulation.Width > 120)
        {
            DrawHangingStar(dc, _simulation.Star);
        }

        // 5. Render icicles / ice crystals along top edge
        var icicles = _simulation.Icicles;
        for (int i = 0; i < icicles.Count; i++)
        {
            DrawIcicle(dc, icicles[i]);
        }

        // 6. Render falling & flung snowflakes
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
        double angleDeg = (s.TiltAngle + s.FlipAngle) * (180.0 / Math.PI);
        dc.PushTransform(new RotateTransform(angleDeg, s.X, baseY - 26.0 * sc * (s.FlipAngle > 0 ? 1 : 0)));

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

        // Rosy cheeks when hovered
        if (s.Blush > 0.05)
        {
            dc.PushOpacity(s.Blush);
            dc.DrawEllipse(BlushBrush, null, new Point(s.X - 5.2 * sc, yHead + 1.8 * sc), 2.1 * sc, 1.4 * sc);
            dc.DrawEllipse(BlushBrush, null, new Point(s.X + 5.2 * sc, yHead + 1.8 * sc), 2.1 * sc, 1.4 * sc);
            dc.Pop();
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

        // Top hat (tips upward & tilts slightly when hovered!)
        double hatBaseY = yHead - rHead * 0.82 - s.HatTip * 6.5 * sc;
        dc.PushTransform(new RotateTransform(-s.HatTip * 16.0, s.X, hatBaseY));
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

        dc.Pop();
    }

    private static void DrawSnowplow(DrawingContext dc, SnowplowTruck p)
    {
        double x = p.X;
        double y = p.Y;

        // Truck chassis / rear bed
        dc.DrawRoundedRectangle(PlowBodyBrush, null, new Rect(x - 36, y - 28, 42, 18), 3, 3);
        // Truck cab
        dc.DrawRoundedRectangle(PlowBodyBrush, null, new Rect(x + 2, y - 36, 30, 26), 4, 4);
        // Cab windshield
        dc.DrawRoundedRectangle(PlowCabWindowBrush, null, new Rect(x + 12, y - 32, 16, 12), 2, 2);

        // Blinking amber roof beacon
        bool beaconOn = Math.Sin(p.BeaconPhase) > 0;
        if (beaconOn)
            dc.DrawEllipse(BeaconGlowBrush, null, new Point(x + 14, y - 40), 9, 9);
        dc.DrawRoundedRectangle(beaconOn ? PlowBodyBrush : HatBrush, null, new Rect(x + 10, y - 41, 8, 5), 2, 2);

        // Plow arm + angled front snowplow blade
        dc.DrawLine(StickArmPen, new Point(x + 30, y - 16), new Point(x + 44, y - 10));
        var bladeGeo = new StreamGeometry();
        using (var ctx = bladeGeo.Open())
        {
            ctx.BeginFigure(new Point(x + 40, y - 26), true, true);
            ctx.LineTo(new Point(x + 56, y - 2), false, false);
            ctx.LineTo(new Point(x + 48, y), false, false);
            ctx.LineTo(new Point(x + 35, y - 22), false, false);
        }
        bladeGeo.Freeze();
        dc.DrawGeometry(PlowBladeBrush, null, bladeGeo);

        // Wheels
        double[] wheelXs = [x - 20, x + 16];
        for (int i = 0; i < wheelXs.Length; i++)
        {
            double wx = wheelXs[i];
            double wy = y - 8;
            dc.DrawEllipse(HatBrush, null, new Point(wx, wy), 8.5, 8.5);
            dc.DrawEllipse(PlowBladeBrush, PlowRimPen, new Point(wx, wy), 4.0, 4.0);
        }
    }

    private static void DrawIcicle(DrawingContext dc, Icicle ic)
    {
        if (ic.Length < 1.5) return;
        double hw = ic.Width * 0.5;
        double y0 = ic.Y;
        double yTip = ic.Y + ic.Length;

        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(new Point(ic.X - hw, y0), true, true);
            ctx.LineTo(new Point(ic.X + hw, y0), false, false);
            ctx.LineTo(new Point(ic.X, yTip), false, false);
        }
        geo.Freeze();

        dc.PushOpacity(ic.Opacity);
        dc.DrawGeometry(IcicleBrush, null, geo);
        dc.DrawLine(new System.Windows.Media.Pen(IcicleHighlightBrush, 1.0), new Point(ic.X - hw * 0.25, y0 + 1), new Point(ic.X, yTip - 2));
        dc.Pop();
    }

    private static void DrawCozyCabin(DrawingContext dc, double cx, double baseY)
    {
        // Chimney
        dc.DrawRectangle(CabinRoofBrush, null, new Rect(cx + 12, baseY - 50, 8, 16));
        // Cabin walls
        dc.DrawRoundedRectangle(CabinWallBrush, null, new Rect(cx - 24, baseY - 30, 48, 30), 2, 2);
        // Door
        dc.DrawRoundedRectangle(CabinRoofBrush, null, new Rect(cx - 5, baseY - 18, 10, 18), 2, 2);
        // Warm glowing windows
        dc.DrawRoundedRectangle(CabinWindowBrush, null, new Rect(cx - 19, baseY - 22, 9, 9), 1.5, 1.5);
        dc.DrawRoundedRectangle(CabinWindowBrush, null, new Rect(cx + 10, baseY - 22, 9, 9), 1.5, 1.5);

        // Roof + snow cap
        var roofGeo = new StreamGeometry();
        using (var ctx = roofGeo.Open())
        {
            ctx.BeginFigure(new Point(cx - 30, baseY - 28), true, true);
            ctx.LineTo(new Point(cx, baseY - 50), false, false);
            ctx.LineTo(new Point(cx + 30, baseY - 28), false, false);
        }
        roofGeo.Freeze();
        dc.DrawGeometry(CabinRoofBrush, null, roofGeo);

        var snowRoofGeo = new StreamGeometry();
        using (var ctx = snowRoofGeo.Open())
        {
            ctx.BeginFigure(new Point(cx - 31, baseY - 28), true, true);
            ctx.LineTo(new Point(cx, baseY - 52), false, false);
            ctx.LineTo(new Point(cx + 31, baseY - 28), false, false);
            ctx.LineTo(new Point(cx + 26, baseY - 26), false, false);
            ctx.LineTo(new Point(cx, baseY - 45), false, false);
            ctx.LineTo(new Point(cx - 26, baseY - 26), false, false);
        }
        snowRoofGeo.Freeze();
        dc.DrawGeometry(SnowPileBrush, null, snowRoofGeo);
    }

    private static void DrawGingerbreadMan(DrawingContext dc, GingerbreadMan g)
    {
        double hop = g.HopPhase > 0 ? Math.Abs(Math.Sin(g.HopPhase)) * 3.0 : 0;
        double y = g.Y - hop;

        // Legs
        dc.DrawRoundedRectangle(GingerbreadBrush, null, new Rect(g.X - 6, y - 9, 4.5, 9), 2, 2);
        dc.DrawRoundedRectangle(GingerbreadBrush, null, new Rect(g.X + 1.5, y - 9, 4.5, 9), 2, 2);
        // Body
        dc.DrawRoundedRectangle(GingerbreadBrush, null, new Rect(g.X - 6.5, y - 22, 13, 14), 4, 4);
        // Arms
        double wave = g.WaveTimer > 0 ? Math.Sin(g.WaveTimer * 16.0) * 4.0 : 0;
        dc.DrawRoundedRectangle(GingerbreadBrush, null, new Rect(g.X - 12, y - 21, 6, 4), 2, 2);
        dc.DrawRoundedRectangle(GingerbreadBrush, null, new Rect(g.X + 6, y - 21 - wave, 6, 4), 2, 2);
        // Head
        dc.DrawEllipse(GingerbreadBrush, null, new Point(g.X, y - 27), 6.5, 6.5);
        // Icing eyes & buttons
        dc.DrawEllipse(IcingBrush, null, new Point(g.X - 2.2, y - 28), 1.1, 1.1);
        dc.DrawEllipse(IcingBrush, null, new Point(g.X + 2.2, y - 28), 1.1, 1.1);
        dc.DrawEllipse(ScarfBrushes[0], null, new Point(g.X, y - 17), 1.4, 1.4);
        dc.DrawEllipse(ScarfBrushes[2], null, new Point(g.X, y - 13), 1.4, 1.4);
    }

    private static void DrawDesktopChristmasGarland(DrawingContext dc, double width, double time)
    {
        const double swagWidth = 140.0;
        const double bulbSpacing = 24.0;
        int colorIdx = 0;

        for (double sx = 0; sx < width; sx += swagWidth)
        {
            double ex = Math.Min(width, sx + swagWidth);
            double span = ex - sx;
            if (span < 20) break;

            // Curved pine-green garland swag
            var swagGeo = new StreamGeometry();
            using (var ctx = swagGeo.Open())
            {
                ctx.BeginFigure(new Point(sx, 2.0), false, false);
                ctx.QuadraticBezierTo(new Point(sx + span * 0.5, 20.0), new Point(ex, 2.0), true, true);
            }
            swagGeo.Freeze();
            dc.DrawGeometry(null, GarlandPen, swagGeo);

            // Twinkling Christmas bulbs along the garland curve
            for (double lx = 12.0; lx < span - 8.0; lx += bulbSpacing)
            {
                double t = lx / span;
                double px = sx + lx;
                // Quadratic Bezier Y at parameter t: 2*(1-t)*t*18 + 2
                double py = 2.0 + 2.0 * (1.0 - t) * t * 18.0 + 3.5;

                int c = colorIdx % LightBrushes.Length;
                double twinkle = 0.52 + 0.48 * Math.Sin(time * 3.4 + colorIdx * 1.15);

                dc.PushOpacity(twinkle);
                dc.DrawEllipse(LightGlowBrushes[c], null, new Point(px, py), 9.0, 9.0);
                dc.DrawEllipse(LightBrushes[c], null, new Point(px, py), 3.6, 4.6);
                dc.Pop();
                colorIdx++;
            }
        }
    }

    private static void DrawSantaSleigh(DrawingContext dc, SantaSleigh santa)
    {
        double x = santa.X;
        double y = santa.Y + Math.Sin(santa.BobPhase) * 9.0;

        dc.PushTransform(new ScaleTransform(1.85, 1.85, x, y));

        // Reins connecting sleigh to lead reindeer
        dc.DrawLine(StarStringPen, new Point(x + 28, y - 6), new Point(x + 195, y - 10));

        // 4 Reindeer pulling the sleigh (front one is Rudolph!)
        for (int r = 0; r < 4; r++)
        {
            double rx = x + 62 + r * 42;
            double ry = y - 6 + Math.Sin(santa.BobPhase + r * 0.85) * 4.5;

            // Body & neck/head
            dc.DrawRoundedRectangle(ReindeerBrush, null, new Rect(rx - 12, ry - 8, 22, 11), 5, 5);
            dc.DrawRoundedRectangle(ReindeerBrush, null, new Rect(rx + 6, ry - 17, 7, 11), 3, 3);
            dc.DrawEllipse(ReindeerBrush, null, new Point(rx + 12, ry - 17), 6.5, 4.8);
            // Antlers
            dc.DrawLine(StickArmPen, new Point(rx + 9, ry - 21), new Point(rx + 5, ry - 29));
            dc.DrawLine(StickArmPen, new Point(rx + 12, ry - 21), new Point(rx + 15, ry - 29));
            // Legs (galloping)
            double legSwing = Math.Sin(santa.BobPhase * 2.2 + r) * 4.5;
            dc.DrawLine(StickArmPen, new Point(rx - 8, ry + 2), new Point(rx - 10 - legSwing, ry + 11));
            dc.DrawLine(StickArmPen, new Point(rx + 6, ry + 2), new Point(rx + 8 + legSwing, ry + 11));

            // Rudolph's glowing red nose on the lead reindeer!
            if (r == 3)
            {
                dc.DrawEllipse(LightGlowBrushes[0], null, new Point(rx + 18, ry - 17), 8, 8);
                dc.DrawEllipse(LightBrushes[0], null, new Point(rx + 18, ry - 17), 3.2, 3.2);
            }
        }

        // Sleigh runners (gold)
        dc.DrawLine(StarStringPen, new Point(x - 28, y + 10), new Point(x + 28, y + 10));
        dc.DrawLine(StarStringPen, new Point(x + 28, y + 10), new Point(x + 34, y + 2));

        // Sleigh body
        dc.DrawRoundedRectangle(SleighBrush, null, new Rect(x - 26, y - 8, 50, 17), 5, 5);
        dc.DrawRoundedRectangle(GoldStarBrush, null, new Rect(x - 26, y - 9, 50, 3), 1.5, 1.5);

        // Santa sitting in sleigh
        dc.DrawEllipse(SleighBrush, null, new Point(x - 4, y - 14), 9, 9);
        dc.DrawEllipse(IcingBrush, null, new Point(x - 4, y - 22), 6, 5.5); // Beard
        dc.DrawEllipse(SleighBrush, null, new Point(x - 4, y - 27), 6.5, 5); // Hat
        dc.DrawEllipse(IcingBrush, null, new Point(x - 10, y - 27), 2.5, 2.5); // Pom-pom

        dc.Pop();
    }

    private static void DrawBlastRing(DrawingContext dc, BlastRing ring)
    {
        if (ring.Opacity <= 0.02) return;
        var brush = LightBrushes[ring.ColorVariant % LightBrushes.Length];
        var glowBrush = LightGlowBrushes[ring.ColorVariant % LightGlowBrushes.Length];
        var ringPen = new System.Windows.Media.Pen(brush, 3.2);

        dc.PushOpacity(ring.Opacity);
        dc.DrawEllipse(glowBrush, ringPen, new Point(ring.X, ring.Y), ring.Radius, ring.Radius * 0.42);
        dc.DrawEllipse(null, new System.Windows.Media.Pen(IcingBrush, 1.8), new Point(ring.X, ring.Y), ring.Radius * 0.72, ring.Radius * 0.30);
        dc.Pop();
    }

    private static void DrawPresent(DrawingContext dc, GiftPresent p)
    {
        dc.PushTransform(new RotateTransform(p.Angle * (180.0 / Math.PI), p.X, p.Y));
        var boxBrush = ScarfBrushes[p.ColorVariant % ScarfBrushes.Length];
        dc.DrawRoundedRectangle(boxBrush, null, new Rect(p.X - 9, p.Y - 9, 18, 18), 2.5, 2.5);
        // Gold ribbon cross + bow
        dc.DrawRectangle(GoldStarBrush, null, new Rect(p.X - 2, p.Y - 9, 4, 18));
        dc.DrawRectangle(GoldStarBrush, null, new Rect(p.X - 9, p.Y - 2, 18, 4));
        dc.DrawEllipse(GoldStarBrush, null, new Point(p.X - 3, p.Y - 10.5), 3.5, 2.2);
        dc.DrawEllipse(GoldStarBrush, null, new Point(p.X + 3, p.Y - 10.5), 3.5, 2.2);
        dc.Pop();
    }

    private static void DrawHangingStar(DrawingContext dc, HangingStar star)
    {
        double sx = star.AnchorX + Math.Sin(star.Angle) * star.Length;
        double sy = Math.Cos(star.Angle) * star.Length;

        // Hanging string from top edge + tiny brass ring
        dc.DrawLine(StarStringPen, new Point(star.AnchorX, 0), new Point(sx, sy));

        double twinkle = 0.65 + 0.35 * Math.Sin(star.TwinklePhase);
        double glowRadius = 26.0 + star.GlowBoost * 20.0;
        dc.PushOpacity(Math.Clamp(twinkle * 0.45 + star.GlowBoost * 0.45, 0.25, 0.95));
        dc.DrawEllipse(GoldGlowBrush, null, new Point(sx, sy), glowRadius, glowRadius);
        dc.DrawEllipse(GoldGlowBrush, null, new Point(sx, sy), glowRadius * 0.55, glowRadius * 0.55);
        dc.Pop();

        // Subtle 4-way starlight lens flare rays
        double rayLen = 22.0 + star.GlowBoost * 14.0;
        var rayPen = new System.Windows.Media.Pen(GoldStarHighlightBrush, 1.1);
        dc.PushOpacity(0.35 + star.GlowBoost * 0.45);
        dc.DrawLine(rayPen, new Point(sx - rayLen, sy), new Point(sx + rayLen, sy));
        dc.DrawLine(rayPen, new Point(sx, sy - rayLen), new Point(sx, sy + rayLen));
        dc.Pop();

        // 3D faceted 5-pointed star (10 alternating bright-gold & warm-amber triangles meeting at center)
        double outerR = 16.5 + star.GlowBoost * 3.0;
        double innerR = 7.0;
        var center = new Point(sx, sy);
        var pts = new Point[10];
        for (int i = 0; i < 10; i++)
        {
            double r = (i % 2 == 0) ? outerR : innerR;
            double ang = star.Angle - Math.PI / 2.0 + i * (Math.PI / 5.0);
            pts[i] = new Point(sx + Math.Cos(ang) * r, sy + Math.Sin(ang) * r);
        }

        for (int i = 0; i < 10; i++)
        {
            var facetGeo = new StreamGeometry();
            using (var ctx = facetGeo.Open())
            {
                ctx.BeginFigure(center, true, true);
                ctx.LineTo(pts[i], false, false);
                ctx.LineTo(pts[(i + 1) % 10], false, false);
            }
            facetGeo.Freeze();
            var facetBrush = (i % 2 == 0) ? GoldStarBrush : GoldStarDarkBrush;
            dc.DrawGeometry(facetBrush, null, facetGeo);
        }

        // Specular center glint
        dc.DrawEllipse(GoldStarHighlightBrush, null, new Point(sx - 1.5, sy - 1.5), 2.5, 2.5);
    }
}
