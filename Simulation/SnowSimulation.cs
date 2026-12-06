using System.Windows;
using System.Windows.Media;
using WinSnow.Models;
using WinSnow.Platform;

namespace WinSnow.Simulation;

public struct Snowflake
{
    public double X;
    public double Y;
    public double Vx;
    public double Vy;
    public double Radius;
    public double Opacity;
    public double SwayPhase;
    public double SwaySpeed;
    public bool IsFlung; // True when kicked up by shoveling or a moving window
}

public sealed class LocalLedge
{
    public IntPtr Handle;
    public double Left;
    public double Right;
    public double Top;
}

public sealed class Snowman
{
    public double X;
    public double Y;
    public double Vy;
    public double Scale;
    public double TiltAngle;
    public double TiltVelocity;
    public int ScarfVariant; // 0 = red, 1 = blue, 2 = green

    // Autonomous life & interactivity
    public double TargetX;
    public double WanderTimer;
    public double HopPhase;
    public double WaveTimer;
    public double BlinkTimer;
    public double ThrowCooldown;
    public double LookX; // -1 .. 1 toward cursor
    public double LookY; // -1 .. 1 toward cursor
    public double HatSnow; // 0 .. 4
    public double HatTip;  // 0 .. 1 (tips hat when hovered)
    public double Blush;   // 0 .. 1 (rosy cheeks when hovered)
    public double FlipAngle; // 0 .. 2*PI joyful flip
    public double FlipVel;
}

public sealed class SnowplowTruck
{
    public double X;
    public double Y;
    public double Speed;
    public double WheelPhase;
    public double BeaconPhase;
    public bool Active;
}

internal sealed class WindowDrift
{
    public double LastLeft;
    public double LastTop;
    public double[] Heights = [];
}

public sealed class SnowSimulation
{
    public const double BucketWidth = 4.0;
    private const double MaxWindowPileHeight = 16.0;

    private readonly Random _rng = new();
    private readonly List<Snowflake> _flakes = new(450);
    private readonly List<Snowman> _snowmen = new(16);
    private readonly SnowplowTruck _plow = new();
    private readonly Dictionary<IntPtr, WindowDrift> _windowDrifts = new();
    private readonly HashSet<IntPtr> _activeHandles = new();
    private readonly Dictionary<IntPtr, (double Left, double Right, double Top)> _boundsByHandle = new();
    private readonly List<IntPtr> _toRemove = new();

    private double _width;
    private double _height;
    private double _pileBaselineY;
    private double[] _bottomPile = [];
    private double _spawnAccumulator;
    private double _lastCursorX = double.NaN;
    private double _lastCursorY = double.NaN;

    public IReadOnlyList<Snowflake> Flakes => _flakes;
    public IReadOnlyList<Snowman> Snowmen => _snowmen;
    public SnowplowTruck Plow => _plow;
    public double[] BottomPile => _bottomPile;
    public double PileBaselineY => _pileBaselineY;
    public double Width => _width;
    public double Height => _height;

    public void Resize(double width, double height, double pileBaselineY)
    {
        if (width <= 0 || height <= 0) return;

        int newBuckets = Math.Max(1, (int)Math.Ceiling(width / BucketWidth));
        if (_bottomPile.Length != newBuckets)
        {
            var next = new double[newBuckets];
            int copyLen = Math.Min(_bottomPile.Length, newBuckets);
            Array.Copy(_bottomPile, next, copyLen);
            _bottomPile = next;
        }

        _width = width;
        _height = height;
        _pileBaselineY = Math.Clamp(pileBaselineY, 40, height);
    }

    public void ClearPiles()
    {
        // Shed window drifts as falling snow, and dispatch the snowplow truck along the bottom pile!
        foreach (var drift in _windowDrifts.Values)
            ReleaseDriftAsSnow(drift);
        _windowDrifts.Clear();

        if (_width > 0)
        {
            _plow.Active = true;
            _plow.X = -110.0;
            _plow.Y = _pileBaselineY;
            _plow.Speed = Math.Max(260.0, _width * 0.24);
            _plow.WheelPhase = 0;
            _plow.BeaconPhase = 0;
        }
        else
        {
            Array.Clear(_bottomPile);
        }
    }

    public void ClearSnowmen()
    {
        _snowmen.Clear();
    }

    public void SpawnSnowman(double? xDip = null)
    {
        if (_width <= 80) return;

        double x = xDip ?? (60.0 + _rng.NextDouble() * Math.Max(40.0, _width - 120.0));
        double scale = 0.85 + _rng.NextDouble() * 0.35;

        // Scoop a little snow around the snowman's base to make it look nestled in
        int centerBucket = Math.Clamp((int)(x / BucketWidth), 0, _bottomPile.Length - 1);
        for (int b = Math.Max(0, centerBucket - 4); b <= Math.Min(_bottomPile.Length - 1, centerBucket + 4); b++)
        {
            _bottomPile[b] = Math.Max(_bottomPile[b], 5.0 * scale);
        }

        _snowmen.Add(new Snowman
        {
            X = x,
            Y = Math.Max(40, _pileBaselineY - 90),
            Vy = 0,
            Scale = scale,
            TiltAngle = 0,
            TiltVelocity = 0,
            ScarfVariant = _rng.Next(3),
            TargetX = x,
            WanderTimer = 2.0 + _rng.NextDouble() * 4.0,
            BlinkTimer = 1.5 + _rng.NextDouble() * 3.5,
            WaveTimer = 1.2 // Wave hello when spawned!
        });
    }

    public void ClearAll()
    {
        ClearPiles();
        _snowmen.Clear();
        _flakes.Clear();
    }

    public void Update(
        double dt,
        AppSettings settings,
        IReadOnlyList<LocalLedge> ledges,
        double cursorX,
        double cursorY,
        bool cursorOnThisMonitor)
    {
        if (_width <= 0 || _height <= 0 || dt <= 0)
            return;

        dt = Math.Min(dt, 0.05);

        // Cursor velocity for shoveling
        double cursorVx = 0;
        double cursorVy = 0;
        if (cursorOnThisMonitor && !double.IsNaN(_lastCursorX))
        {
            cursorVx = (cursorX - _lastCursorX) / dt;
            cursorVy = (cursorY - _lastCursorY) / dt;
        }
        _lastCursorX = cursorOnThisMonitor ? cursorX : double.NaN;
        _lastCursorY = cursorOnThisMonitor ? cursorY : double.NaN;

        // Sync window drifts with current ledges
        SyncWindowDrifts(ledges, settings.SettleOnWindows);

        // Spawn new snowflakes if enabled
        if (settings.Enabled)
        {
            int maxFlakes = (int)(80 + settings.SnowRate * 520);
            double spawnRate = 12 + settings.SnowRate * 130; // flakes per second
            _spawnAccumulator += spawnRate * dt;

            while (_spawnAccumulator >= 1.0 && _flakes.Count < maxFlakes)
            {
                _spawnAccumulator -= 1.0;
                SpawnFlake(settings);
            }
            if (_flakes.Count >= maxFlakes)
                _spawnAccumulator = 0;
        }

        double baseSpeed = 35.0 + settings.FallSpeed * 145.0;
        double windAccel = settings.Wind * 110.0;

        // Update snowflakes
        for (int i = _flakes.Count - 1; i >= 0; i--)
        {
            var f = _flakes[i];
            f.SwayPhase += f.SwaySpeed * dt;

            double targetVx = windAccel + Math.Sin(f.SwayPhase) * (12.0 + f.Radius * 4.0);
            double targetVy = baseSpeed * (0.65 + f.Radius * 0.14);

            if (f.IsFlung)
            {
                // Gravity pulls flung snow back down smoothly
                f.Vx += (targetVx - f.Vx) * 2.2 * dt;
                f.Vy += (targetVy - f.Vy + 180.0) * 2.5 * dt;
                if (f.Vy > targetVy * 0.9)
                    f.IsFlung = false;
            }
            else
            {
                f.Vx += (targetVx - f.Vx) * 3.0 * dt;
                f.Vy += (targetVy - f.Vy) * 3.0 * dt;
            }

            // Cursor parting
            if (settings.CursorParting && cursorOnThisMonitor)
            {
                double dx = f.X - cursorX;
                double dy = f.Y - cursorY;
                double distSq = dx * dx + dy * dy;
                const double partRadius = 72.0;
                if (distSq < partRadius * partRadius && distSq > 1.0)
                {
                    double dist = Math.Sqrt(distSq);
                    double strength = (1.0 - dist / partRadius);
                    double push = strength * strength * 580.0 * dt;
                    f.Vx += (dx / dist) * push;
                    f.Vy += (dy / dist) * push * 0.55;
                }
            }

            f.X += f.Vx * dt;
            f.Y += f.Vy * dt;

            // Wrap horizontally
            if (f.X < -12) f.X += _width + 24;
            else if (f.X > _width + 12) f.X -= _width + 24;

            // Check landing on window top edges
            if (!f.IsFlung && settings.SettleOnWindows && f.Vy > 0 && TryLandOnWindow(ref f, ledges))
            {
                _flakes.RemoveAt(i);
                continue;
            }

            // Check landing on bottom pile
            if (settings.PileAtBottom && f.Vy > 0)
            {
                int bucket = Math.Clamp((int)(f.X / BucketWidth), 0, _bottomPile.Length - 1);
                double surfaceY = _pileBaselineY - _bottomPile[bucket];
                if (f.Y >= surfaceY)
                {
                    double add = (0.35 + f.Radius * 0.25);
                    if (_bottomPile[bucket] < settings.MaxPileHeight)
                    {
                        _bottomPile[bucket] = Math.Min(settings.MaxPileHeight, _bottomPile[bucket] + add);
                    }
                    _flakes.RemoveAt(i);
                    continue;
                }
            }

            // Remove if below screen
            if (f.Y > _height + 16)
            {
                _flakes.RemoveAt(i);
                continue;
            }

            _flakes[i] = f;
        }

        // Cursor shoveling in bottom pile & window drifts
        if (settings.CursorShoveling && cursorOnThisMonitor)
        {
            double speed = Math.Sqrt(cursorVx * cursorVx + cursorVy * cursorVy);
            if (speed > 15.0)
            {
                if (settings.PileAtBottom)
                    ShovelPile(_bottomPile, 0, _pileBaselineY, cursorX, cursorY, cursorVx, cursorVy, settings);

                if (settings.SettleOnWindows)
                    ShovelWindowDrifts(ledges, cursorX, cursorY, cursorVx, cursorVy, settings);
            }
        }

        // Smooth / avalanche piles slightly so drifts look organic
        if (settings.PileAtBottom)
            SmoothPile(_bottomPile, dt);

        foreach (var drift in _windowDrifts.Values)
            SmoothPile(drift.Heights, dt);

        // Update snowplow truck if active
        if (_plow.Active)
        {
            _plow.X += _plow.Speed * dt;
            _plow.Y = _pileBaselineY;
            _plow.WheelPhase += dt * 16.0;
            _plow.BeaconPhase += dt * 10.0;

            double bladeX = _plow.X + 54.0;
            int minB = Math.Clamp((int)((bladeX - 18.0) / BucketWidth), 0, _bottomPile.Length - 1);
            int maxB = Math.Clamp((int)((bladeX + 10.0) / BucketWidth), 0, _bottomPile.Length - 1);
            double clearedVol = 0;

            for (int b = minB; b <= maxB; b++)
            {
                if (_bottomPile[b] > 0.2)
                {
                    clearedVol += _bottomPile[b];
                    _bottomPile[b] = 0;
                }
            }

            if (clearedVol > 0.5)
            {
                int sprayCount = Math.Min(8, (int)Math.Ceiling(clearedVol * 0.25));
                for (int k = 0; k < sprayCount && _flakes.Count < 850; k++)
                {
                    _flakes.Add(new Snowflake
                    {
                        X = bladeX + (_rng.NextDouble() - 0.3) * 14.0,
                        Y = _pileBaselineY - 6.0 - _rng.NextDouble() * 14.0,
                        Vx = _plow.Speed * (0.45 + _rng.NextDouble() * 0.45),
                        Vy = -110.0 - _rng.NextDouble() * 150.0,
                        Radius = 1.8 + _rng.NextDouble() * 2.4,
                        Opacity = 0.92,
                        SwayPhase = _rng.NextDouble() * 6.28,
                        SwaySpeed = 2.0,
                        IsFlung = true
                    });
                }
            }

            // Make snowmen hop safely out of the plow's path
            for (int i = 0; i < _snowmen.Count; i++)
            {
                var sm = _snowmen[i];
                if (Math.Abs(sm.X - bladeX) < 38.0 && sm.Y >= _pileBaselineY - 2.0)
                {
                    sm.Vy = -240.0;
                    sm.Y -= 3.0;
                    sm.WaveTimer = 1.2;
                }
            }

            if (_plow.X > _width + 130.0)
                _plow.Active = false;
        }

        // Update snowmen (waddling, blinking, eye-tracking, waving, hat-tip, blushing, flips, snowball fights)
        for (int i = 0; i < _snowmen.Count; i++)
        {
            var s = _snowmen[i];
            if (s.Y < _pileBaselineY)
            {
                s.Vy += 520.0 * dt;
                s.Y += s.Vy * dt;
                if (s.Y >= _pileBaselineY)
                {
                    s.Y = _pileBaselineY;
                    s.Vy = Math.Abs(s.Vy) > 70 ? -s.Vy * 0.25 : 0;
                    if (s.HatSnow > 0.5) s.HatSnow *= 0.4;
                }
            }
            else
            {
                s.Y = _pileBaselineY;
            }

            // Blinking
            s.BlinkTimer -= dt;
            if (s.BlinkTimer <= -0.14)
            {
                s.BlinkTimer = 2.2 + _rng.NextDouble() * 4.0;
            }

            // Waving & cooldowns
            if (s.WaveTimer > 0)
                s.WaveTimer = Math.Max(0, s.WaveTimer - dt);

            if (s.ThrowCooldown > 0)
                s.ThrowCooldown = Math.Max(0, s.ThrowCooldown - dt);

            // Joyful flip animation
            if (s.FlipVel > 0 || s.FlipAngle > 0)
            {
                s.FlipAngle += s.FlipVel * dt;
                if (s.FlipAngle >= Math.PI * 2.0)
                {
                    s.FlipAngle = 0;
                    s.FlipVel = 0;
                }
            }

            // Autonomous wandering along the taskbar
            s.WanderTimer -= dt;
            if (s.WanderTimer <= 0)
            {
                s.WanderTimer = 3.5 + _rng.NextDouble() * 5.0;
                double offset = (_rng.NextDouble() - 0.5) * 260.0;
                s.TargetX = Math.Clamp(s.X + offset, 45.0, Math.Max(60.0, _width - 45.0));
                if (_rng.NextDouble() < 0.35)
                    s.WaveTimer = 1.4;
            }

            double dxTarget = s.TargetX - s.X;
            if (Math.Abs(dxTarget) > 3.0 && s.Y >= _pileBaselineY - 1.0)
            {
                double walkSpeed = 28.0 * s.Scale;
                double step = Math.Sign(dxTarget) * Math.Min(Math.Abs(dxTarget), walkSpeed * dt);
                s.X += step;
                s.HopPhase += dt * 11.0;
                s.TiltVelocity += (Math.Sin(s.HopPhase) * 0.14 - s.TiltAngle) * 24.0 * dt;
            }
            else
            {
                s.HopPhase = 0;
            }

            // Snowman-to-snowman greetings & playful snowball fights
            for (int j = i + 1; j < _snowmen.Count; j++)
            {
                var other = _snowmen[j];
                double sdx = other.X - s.X;
                if (Math.Abs(sdx) < 110.0)
                {
                    if (s.ThrowCooldown <= 0 && _rng.NextDouble() < 0.04 && _flakes.Count < 850)
                    {
                        s.ThrowCooldown = 3.0 + _rng.NextDouble() * 2.5;
                        s.WaveTimer = 1.2;
                        other.WaveTimer = 1.2;
                        double dir = Math.Sign(sdx == 0 ? 1 : sdx);
                        _flakes.Add(new Snowflake
                        {
                            X = s.X + dir * 12.0 * s.Scale,
                            Y = s.Y - 36.0 * s.Scale,
                            Vx = dir * (110.0 + _rng.NextDouble() * 55.0),
                            Vy = -140.0 - _rng.NextDouble() * 50.0,
                            Radius = 3.0 * s.Scale,
                            Opacity = 0.96,
                            SwayPhase = 0,
                            SwaySpeed = 1.5,
                            IsFlung = true
                        });
                    }
                }
            }

            // Eye tracking, hat-tip, blushing & cursor interaction
            bool hoveringHead = false;
            if (cursorOnThisMonitor)
            {
                double cdx = cursorX - s.X;
                double cdy = cursorY - (s.Y - 52.0 * s.Scale);
                double dist = Math.Sqrt(cdx * cdx + cdy * cdy);

                if (dist > 1.0)
                {
                    s.LookX = Math.Clamp(cdx / 180.0, -1.0, 1.0);
                    s.LookY = Math.Clamp(cdy / 180.0, -1.0, 1.0);
                }

                // Hovering near head -> tip hat & blush!
                if (dist < 28.0 * s.Scale)
                {
                    hoveringHead = true;
                    s.WaveTimer = Math.Max(s.WaveTimer, 0.8);
                }

                // Close interaction: wave, hop, flip on fast swipe, and toss a playful snowball!
                if (dist < 64.0 * s.Scale)
                {
                    s.WaveTimer = Math.Max(s.WaveTimer, 0.9);
                    s.TiltVelocity += Math.Clamp(cursorVx * 0.01, -18.0, 18.0) * dt;

                    double cursorSpeed = Math.Sqrt(cursorVx * cursorVx + cursorVy * cursorVy);
                    if (cursorSpeed > 420.0 && s.Y >= _pileBaselineY - 1.0 && s.FlipVel == 0)
                    {
                        // Joyful 360° flip jump on fast cursor swipe!
                        s.Vy = -220.0;
                        s.Y -= 3.0;
                        s.FlipVel = 11.0;
                    }
                    else if (cursorSpeed > 180.0 && s.Y >= _pileBaselineY - 1.0)
                    {
                        s.Vy = -140.0 - _rng.NextDouble() * 55.0;
                        s.Y -= 2.0;
                    }

                    if (s.ThrowCooldown <= 0 && _flakes.Count < 850)
                    {
                        s.ThrowCooldown = 2.4 + _rng.NextDouble() * 1.6;
                        double throwDir = cdx >= 0 ? 1.0 : -1.0;
                        _flakes.Add(new Snowflake
                        {
                            X = s.X + throwDir * 14.0 * s.Scale,
                            Y = s.Y - 36.0 * s.Scale,
                            Vx = throwDir * (90.0 + _rng.NextDouble() * 90.0) + cdx * 0.8,
                            Vy = -190.0 - _rng.NextDouble() * 90.0,
                            Radius = 3.2 * s.Scale,
                            Opacity = 0.95,
                            SwayPhase = 0,
                            SwaySpeed = 1.5,
                            IsFlung = true
                        });
                    }
                }
            }
            else
            {
                s.LookX *= 0.92;
                s.LookY *= 0.92;
            }

            // Smooth hat-tip & blushing transitions
            double targetTip = hoveringHead ? 1.0 : 0.0;
            s.HatTip += (targetTip - s.HatTip) * Math.Min(1.0, dt * 10.0);
            s.Blush += (targetTip - s.Blush) * Math.Min(1.0, dt * 8.0);

            // Gentle snow dusting on hat
            if (settings.Enabled && s.HatSnow < 3.8)
            {
                s.HatSnow = Math.Min(3.8, s.HatSnow + settings.SnowRate * 0.35 * dt);
            }

            // Spring-damper back to upright
            s.TiltVelocity += (-s.TiltAngle * 42.0 - s.TiltVelocity * 6.5) * dt;
            s.TiltAngle = Math.Clamp(s.TiltAngle + s.TiltVelocity * dt, -0.28, 0.28);
        }
    }

    private void SpawnFlake(AppSettings settings)
    {
        double minR = 1.1 + settings.FlakeSize * 1.4;
        double maxR = 2.4 + settings.FlakeSize * 4.2;
        double r = minR + _rng.NextDouble() * (maxR - minR);

        _flakes.Add(new Snowflake
        {
            X = _rng.NextDouble() * _width,
            Y = -10.0 - _rng.NextDouble() * 20.0,
            Vx = settings.Wind * 40.0,
            Vy = 30.0 + settings.FallSpeed * 90.0,
            Radius = r,
            Opacity = Math.Clamp(settings.DensityOpacity * (0.45 + _rng.NextDouble() * 0.55), 0.15, 1.0),
            SwayPhase = _rng.NextDouble() * Math.PI * 2.0,
            SwaySpeed = 1.2 + _rng.NextDouble() * 2.2,
            IsFlung = false
        });
    }

    private void SyncWindowDrifts(IReadOnlyList<LocalLedge> ledges, bool enabled)
    {
        if (!enabled)
        {
            foreach (var drift in _windowDrifts.Values)
                ReleaseDriftAsSnow(drift);
            _windowDrifts.Clear();
            return;
        }

        _activeHandles.Clear();
        _boundsByHandle.Clear();

        // Compute bounding span per window handle
        for (int i = 0; i < ledges.Count; i++)
        {
            var l = ledges[i];
            _activeHandles.Add(l.Handle);
            if (_boundsByHandle.TryGetValue(l.Handle, out var b))
            {
                _boundsByHandle[l.Handle] = (Math.Min(b.Left, l.Left), Math.Max(b.Right, l.Right), l.Top);
            }
            else
            {
                _boundsByHandle[l.Handle] = (l.Left, l.Right, l.Top);
            }
        }

        // Release snow from closed/minimized/hidden windows so it tumbles down
        _toRemove.Clear();
        foreach (var kvp in _windowDrifts)
        {
            if (!_activeHandles.Contains(kvp.Key))
                _toRemove.Add(kvp.Key);
        }
        for (int i = 0; i < _toRemove.Count; i++)
        {
            var h = _toRemove[i];
            if (_windowDrifts.TryGetValue(h, out var drift))
            {
                ReleaseDriftAsSnow(drift);
                _windowDrifts.Remove(h);
            }
        }

        // Update or create drifts
        foreach (var (handle, (left, right, top)) in _boundsByHandle)
        {
            int buckets = Math.Max(1, (int)Math.Ceiling((right - left) / BucketWidth));
            if (_windowDrifts.TryGetValue(handle, out var drift))
            {
                // If window jumped suddenly (e.g. dragged fast), shed some snow
                double moveDist = Math.Abs(left - drift.LastLeft) + Math.Abs(top - drift.LastTop);
                if (moveDist > 12.0)
                {
                    for (int i = 0; i < drift.Heights.Length; i++)
                    {
                        if (drift.Heights[i] > 2.5 && _rng.NextDouble() < 0.25 && _flakes.Count < 650)
                        {
                            _flakes.Add(new Snowflake
                            {
                                X = drift.LastLeft + i * BucketWidth,
                                Y = drift.LastTop - drift.Heights[i],
                                Vx = (left - drift.LastLeft) * 0.4 + (_rng.NextDouble() - 0.5) * 40.0,
                                Vy = 20.0 + _rng.NextDouble() * 40.0,
                                Radius = 1.6 + _rng.NextDouble() * 2.0,
                                Opacity = 0.85,
                                SwayPhase = _rng.NextDouble() * 6.28,
                                SwaySpeed = 2.0,
                                IsFlung = true
                            });
                            drift.Heights[i] *= 0.65;
                        }
                    }
                }

                if (drift.Heights.Length != buckets)
                {
                    var next = new double[buckets];
                    Array.Copy(drift.Heights, next, Math.Min(drift.Heights.Length, buckets));
                    drift.Heights = next;
                }
                drift.LastLeft = left;
                drift.LastTop = top;
            }
            else
            {
                _windowDrifts[handle] = new WindowDrift
                {
                    LastLeft = left,
                    LastTop = top,
                    Heights = new double[buckets]
                };
            }
        }
    }

    private void ReleaseDriftAsSnow(WindowDrift drift)
    {
        if (drift.Heights.Length == 0) return;

        for (int i = 0; i < drift.Heights.Length; i++)
        {
            double h = drift.Heights[i];
            if (h <= 0.4) continue;

            // Spawn 1-2 falling flakes proportional to accumulated snow height
            int count = h > 5.0 ? 2 : 1;
            for (int k = 0; k < count && _flakes.Count < 850; k++)
            {
                _flakes.Add(new Snowflake
                {
                    X = drift.LastLeft + i * BucketWidth + _rng.NextDouble() * BucketWidth,
                    Y = drift.LastTop - _rng.NextDouble() * h,
                    Vx = (_rng.NextDouble() - 0.5) * 35.0,
                    Vy = 25.0 + _rng.NextDouble() * 55.0,
                    Radius = Math.Clamp(1.4 + h * 0.18 + _rng.NextDouble() * 1.2, 1.4, 4.2),
                    Opacity = 0.85,
                    SwayPhase = _rng.NextDouble() * 6.28,
                    SwaySpeed = 1.5 + _rng.NextDouble() * 2.0,
                    IsFlung = true
                });
            }
        }
    }

    private bool TryLandOnWindow(ref Snowflake f, IReadOnlyList<LocalLedge> ledges)
    {
        for (int i = 0; i < ledges.Count; i++)
        {
            var l = ledges[i];
            if (f.X < l.Left || f.X > l.Right)
                continue;

            if (!_windowDrifts.TryGetValue(l.Handle, out var drift))
                continue;

            int bucket = (int)((f.X - drift.LastLeft) / BucketWidth);
            if (bucket < 0 || bucket >= drift.Heights.Length)
                continue;

            double surfaceY = l.Top - drift.Heights[bucket];
            if (f.Y >= surfaceY && f.Y <= l.Top + 10.0)
            {
                if (drift.Heights[bucket] < MaxWindowPileHeight)
                {
                    drift.Heights[bucket] = Math.Min(MaxWindowPileHeight, drift.Heights[bucket] + 0.32 + f.Radius * 0.18);
                }
                return true;
            }
        }
        return false;
    }

    private void ShovelPile(
        double[] pile,
        double originX,
        double baselineY,
        double cursorX,
        double cursorY,
        double cursorVx,
        double cursorVy,
        AppSettings settings)
    {
        const double shovelRadius = 26.0;
        int minBucket = Math.Max(0, (int)((cursorX - originX - shovelRadius) / BucketWidth));
        int maxBucket = Math.Min(pile.Length - 1, (int)((cursorX - originX + shovelRadius) / BucketWidth));

        double scooped = 0;
        for (int b = minBucket; b <= maxBucket; b++)
        {
            double bx = originX + b * BucketWidth + BucketWidth * 0.5;
            double topY = baselineY - pile[b];
            if (pile[b] <= 0.5) continue;

            // Check if cursor is touching or below the snow surface near baseline
            if (cursorY >= topY - 12.0 && cursorY <= baselineY + 14.0)
            {
                double dx = Math.Abs(bx - cursorX);
                double factor = Math.Clamp(1.0 - dx / shovelRadius, 0.0, 1.0);
                double targetMax = Math.Max(0.0, baselineY - cursorY - 6.0);
                double newH = Math.Min(pile[b], pile[b] * (1.0 - factor * 0.65) + targetMax * factor * 0.35);
                scooped += (pile[b] - newH);
                pile[b] = newH;
            }
        }

        if (scooped > 0.6)
        {
            // Push some snow to the sides in the direction of movement
            int dir = cursorVx >= 0 ? 1 : -1;
            int edgeBucket = Math.Clamp((int)((cursorX - originX + dir * (shovelRadius + 6.0)) / BucketWidth), 0, pile.Length - 1);
            pile[edgeBucket] = Math.Min(settings.MaxPileHeight, pile[edgeBucket] + scooped * 0.35);

            // Fling a few snowflakes into the air
            int flingCount = Math.Min(5, (int)Math.Ceiling(scooped * 0.5));
            for (int k = 0; k < flingCount && _flakes.Count < 650; k++)
            {
                _flakes.Add(new Snowflake
                {
                    X = cursorX + (_rng.NextDouble() - 0.5) * 18.0,
                    Y = Math.Min(cursorY, baselineY - 4.0),
                    Vx = Math.Clamp(cursorVx * 0.35, -260, 260) + (_rng.NextDouble() - 0.5) * 90.0,
                    Vy = -90.0 - _rng.NextDouble() * 140.0 + Math.Min(0, cursorVy * 0.15),
                    Radius = 1.6 + _rng.NextDouble() * (2.2 * settings.FlakeSize + 1.0),
                    Opacity = Math.Clamp(settings.DensityOpacity, 0.4, 1.0),
                    SwayPhase = _rng.NextDouble() * 6.28,
                    SwaySpeed = 2.0,
                    IsFlung = true
                });
            }
        }
    }

    private void ShovelWindowDrifts(
        IReadOnlyList<LocalLedge> ledges,
        double cursorX,
        double cursorY,
        double cursorVx,
        double cursorVy,
        AppSettings settings)
    {
        foreach (var l in ledges)
        {
            if (cursorX < l.Left - 24 || cursorX > l.Right + 24)
                continue;
            if (cursorY < l.Top - 26 || cursorY > l.Top + 14)
                continue;

            if (_windowDrifts.TryGetValue(l.Handle, out var drift))
            {
                ShovelPile(drift.Heights, drift.LastLeft, l.Top, cursorX, cursorY, cursorVx, cursorVy, settings);
            }
        }
    }

    private static void SmoothPile(double[] pile, double dt)
    {
        if (pile.Length < 3) return;
        double rate = Math.Min(0.45, dt * 8.0);
        for (int i = 1; i < pile.Length - 1; i++)
        {
            double diffL = pile[i] - pile[i - 1];
            if (diffL > 1.8)
            {
                double transfer = (diffL - 1.8) * rate;
                pile[i] -= transfer;
                pile[i - 1] += transfer;
            }
            double diffR = pile[i] - pile[i + 1];
            if (diffR > 1.8)
            {
                double transfer = (diffR - 1.8) * rate;
                pile[i] -= transfer;
                pile[i + 1] += transfer;
            }
        }
    }

    public IEnumerable<(double StartX, double TopY, double[] Heights, int StartBucket, int EndBucket)> GetVisibleWindowDriftSegments(IReadOnlyList<LocalLedge> ledges)
    {
        foreach (var l in ledges)
        {
            if (!_windowDrifts.TryGetValue(l.Handle, out var drift) || drift.Heights.Length == 0)
                continue;

            int startB = Math.Clamp((int)Math.Floor((l.Left - drift.LastLeft) / BucketWidth), 0, drift.Heights.Length - 1);
            int endB = Math.Clamp((int)Math.Ceiling((l.Right - drift.LastLeft) / BucketWidth), 0, drift.Heights.Length - 1);
            if (endB <= startB)
                continue;

            yield return (drift.LastLeft, l.Top, drift.Heights, startB, endB);
        }
    }
}
