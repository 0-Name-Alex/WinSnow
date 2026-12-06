using System.Windows;
using System.Windows.Media;
using WinSnow.Models;
using WinSnow.Platform;
using WinSnow.Services;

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
    public double EndX;
    public double Speed;
    public double WheelPhase;
    public double BeaconPhase;
    public IntPtr TargetWindowHandle; // IntPtr.Zero = bottom taskbar pile
    public bool Active;
}

public sealed class SantaSleigh
{
    public bool Active;
    public double X;
    public double Y;
    public double Speed;
    public double BobPhase;
    public double DropCooldown;
}

public sealed class GiftPresent
{
    public double X;
    public double Y;
    public double Vx;
    public double Vy;
    public double Angle;
    public double Spin;
    public int ColorVariant; // 0 = red, 1 = green, 2 = blue
}

public sealed class HangingStar
{
    public double AnchorX;
    public double Length = 78.0;
    public double Angle;
    public double AngularVel;
    public double GlowBoost;
    public double TwinklePhase;
}

public sealed class BlastRing
{
    public double X;
    public double Y;
    public double Radius;
    public double MaxRadius;
    public double Opacity;
    public int ColorVariant;
}

public sealed class Icicle
{
    public double X;
    public double Width;
    public double Length;
    public double MaxLength;
    public double Opacity;
    public bool Detached;
    public double Y;
    public double Vy;
}

public sealed class Snowball
{
    public double X;
    public double Y;
    public double Vx;
    public double Vy;
    public double Radius;
}

public sealed class GingerbreadMan
{
    public double X;
    public double Y;
    public double TargetX;
    public double WanderTimer;
    public double HopPhase;
    public double WaveTimer;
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
    private readonly List<Icicle> _icicles = new(64);
    private readonly List<Snowball> _snowballs = new(24);
    private readonly List<GingerbreadMan> _gingerbreadMen = new(8);
    private readonly List<SnowplowTruck> _plows = new(8);
    private readonly List<GiftPresent> _presents = new(16);
    private readonly List<BlastRing> _blastRings = new(16);
    private readonly SantaSleigh _santa = new();
    private readonly HangingStar _star = new();
    private readonly Dictionary<IntPtr, WindowDrift> _windowDrifts = new();
    private readonly HashSet<IntPtr> _activeHandles = new();
    private readonly Dictionary<IntPtr, (double Left, double Right, double Top)> _boundsByHandle = new();
    private readonly List<IntPtr> _toRemove = new();

    private double _width;
    private double _height;
    private double _pileBaselineY;
    private double[] _bottomPile = [];
    private double _spawnAccumulator;
    private double _idleSeconds;
    private double _icicleSpawnTimer;
    private double _santaTimer = 42.0;
    private double _lightTime;
    private double _lastCursorX = double.NaN;
    private double _lastCursorY = double.NaN;

    public IReadOnlyList<Snowflake> Flakes => _flakes;
    public IReadOnlyList<Snowman> Snowmen => _snowmen;
    public IReadOnlyList<Icicle> Icicles => _icicles;
    public IReadOnlyList<Snowball> Snowballs => _snowballs;
    public IReadOnlyList<GingerbreadMan> GingerbreadMen => _gingerbreadMen;
    public IReadOnlyList<SnowplowTruck> Plows => _plows;
    public IReadOnlyList<GiftPresent> Presents => _presents;
    public IReadOnlyList<BlastRing> BlastRings => _blastRings;
    public SantaSleigh Santa => _santa;
    public HangingStar Star => _star;
    public double LightTime => _lightTime;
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
        _star.AnchorX = Math.Max(80.0, _width - 82.0);
    }

    public void ClearPiles()
    {
        _plows.Clear();

        if (_width > 0)
        {
            // Taskbar plow
            _plows.Add(new SnowplowTruck
            {
                Active = true,
                X = -110.0,
                Y = _pileBaselineY,
                EndX = _width + 130.0,
                Speed = Math.Max(260.0, _width * 0.24),
                TargetWindowHandle = IntPtr.Zero
            });

            // Also dispatch a snowplow across the top of each visible window that has snow!
            foreach (var (handle, drift) in _windowDrifts)
            {
                bool hasSnow = false;
                for (int i = 0; i < drift.Heights.Length; i++)
                {
                    if (drift.Heights[i] > 0.4) { hasSnow = true; break; }
                }
                if (!hasSnow) continue;

                double wWidth = drift.Heights.Length * BucketWidth;
                _plows.Add(new SnowplowTruck
                {
                    Active = true,
                    X = drift.LastLeft - 55.0,
                    Y = drift.LastTop,
                    EndX = drift.LastLeft + wWidth + 60.0,
                    Speed = Math.Max(200.0, wWidth * 0.45),
                    TargetWindowHandle = handle
                });
            }
        }
        else
        {
            Array.Clear(_bottomPile);
            _windowDrifts.Clear();
        }
    }

    public void SummonSanta(bool playSound)
    {
        if (_width <= 120) return;
        _santa.Active = true;
        _santa.X = -460.0;
        _santa.Y = Math.Clamp(_height * 0.18, 95.0, 195.0);
        _santa.Speed = Math.Max(230.0, _width * 0.20);
        _santa.BobPhase = 0;
        _santa.DropCooldown = 0.55;
        SoundService.PlayJingleBells(playSound);
    }

    public bool TryStackSnowballs()
    {
        if (_snowballs.Count < 3) return false;
        double avgX = (_snowballs[0].X + _snowballs[1].X + _snowballs[2].X) / 3.0;
        double avgR = (_snowballs[0].Radius + _snowballs[1].Radius + _snowballs[2].Radius) / 3.0;
        _snowballs.RemoveRange(0, 3);
        SpawnSnowman(avgX, Math.Clamp(avgR / 10.0, 0.95, 1.55));
        return true;
    }

    public void ClearSnowmen()
    {
        _snowmen.Clear();
        _snowballs.Clear();
        _gingerbreadMen.Clear();
    }

    public void SpawnSnowball(double? xDip = null)
    {
        if (_width <= 80) return;
        double x = xDip ?? (80.0 + _rng.NextDouble() * Math.Max(40.0, _width - 160.0));
        _snowballs.Add(new Snowball
        {
            X = x,
            Y = Math.Max(40, _pileBaselineY - 60),
            Vx = (_rng.NextDouble() - 0.5) * 40.0,
            Vy = 0,
            Radius = 7.5 + _rng.NextDouble() * 3.0
        });
    }

    public void SpawnGingerbreadMan(double? xDip = null)
    {
        if (_width <= 80) return;
        double x = xDip ?? (80.0 + _rng.NextDouble() * Math.Max(40.0, _width - 160.0));
        _gingerbreadMen.Add(new GingerbreadMan
        {
            X = x,
            Y = _pileBaselineY,
            TargetX = x,
            WanderTimer = 1.5 + _rng.NextDouble() * 3.0,
            WaveTimer = 1.5
        });
    }

    public void SpawnSnowman(double? xDip = null, double? scaleOverride = null)
    {
        if (_width <= 80) return;

        double x = xDip ?? (60.0 + _rng.NextDouble() * Math.Max(40.0, _width - 120.0));
        double scale = scaleOverride ?? (0.85 + _rng.NextDouble() * 0.35);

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
        ClearSnowmen();
        _icicles.Clear();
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
        _lightTime += dt;

        // Cursor velocity & idle tracking
        double cursorVx = 0;
        double cursorVy = 0;
        if (cursorOnThisMonitor && !double.IsNaN(_lastCursorX))
        {
            cursorVx = (cursorX - _lastCursorX) / dt;
            cursorVy = (cursorY - _lastCursorY) / dt;
        }
        bool cursorMoved = Math.Abs(cursorVx) > 8.0 || Math.Abs(cursorVy) > 8.0;
        _idleSeconds = cursorMoved ? 0 : _idleSeconds + dt;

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

        // Update all active snowplow trucks (taskbar + window top edges)
        UpdatePlows(dt);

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

        // Update icicles / ice crystals along top edge of screen
        UpdateIcicles(dt, settings, cursorX, cursorY, cursorOnThisMonitor, cursorVx, cursorVy);

        // Update rollable snowballs & merge 3 snowballs into a new Snowman!
        UpdateSnowballs(dt, cursorX, cursorY, cursorOnThisMonitor, cursorVx, cursorVy);

        // Update gingerbread men
        UpdateGingerbreadMen(dt, cursorX, cursorY, cursorOnThisMonitor);

        // Update Santa sleigh & dropping presents (with snow blast!)
        UpdateSantaAndPresents(dt, settings);

        // Update interactive hanging star
        UpdateHangingStar(dt, settings, cursorX, cursorY, cursorOnThisMonitor, cursorVx, cursorVy);
    }

    private void UpdatePlows(double dt)
    {
        for (int pIdx = _plows.Count - 1; pIdx >= 0; pIdx--)
        {
            var plow = _plows[pIdx];
            if (!plow.Active)
            {
                _plows.RemoveAt(pIdx);
                continue;
            }

            plow.X += plow.Speed * dt;
            plow.WheelPhase += dt * 16.0;
            plow.BeaconPhase += dt * 10.0;

            double bladeX = plow.X + 54.0;
            double clearedVol = 0;

            if (plow.TargetWindowHandle == IntPtr.Zero)
            {
                plow.Y = _pileBaselineY;
                int minB = Math.Clamp((int)((bladeX - 18.0) / BucketWidth), 0, _bottomPile.Length - 1);
                int maxB = Math.Clamp((int)((bladeX + 10.0) / BucketWidth), 0, _bottomPile.Length - 1);
                for (int b = minB; b <= maxB; b++)
                {
                    if (_bottomPile[b] > 0.2)
                    {
                        clearedVol += _bottomPile[b];
                        _bottomPile[b] = 0;
                    }
                }

                // Snowmen hop out of the taskbar plow's path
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
            }
            else if (_windowDrifts.TryGetValue(plow.TargetWindowHandle, out var drift))
            {
                plow.Y = drift.LastTop;
                int minB = Math.Clamp((int)((bladeX - drift.LastLeft - 18.0) / BucketWidth), 0, drift.Heights.Length - 1);
                int maxB = Math.Clamp((int)((bladeX - drift.LastLeft + 10.0) / BucketWidth), 0, drift.Heights.Length - 1);
                for (int b = minB; b <= maxB; b++)
                {
                    if (drift.Heights[b] > 0.2)
                    {
                        clearedVol += drift.Heights[b];
                        drift.Heights[b] = 0;
                    }
                }
            }
            else
            {
                _plows.RemoveAt(pIdx);
                continue;
            }

            if (clearedVol > 0.4)
            {
                int sprayCount = Math.Min(8, (int)Math.Ceiling(clearedVol * 0.35));
                for (int k = 0; k < sprayCount && _flakes.Count < 900; k++)
                {
                    _flakes.Add(new Snowflake
                    {
                        X = bladeX + (_rng.NextDouble() - 0.3) * 14.0,
                        Y = plow.Y - 6.0 - _rng.NextDouble() * 12.0,
                        Vx = plow.Speed * (0.45 + _rng.NextDouble() * 0.45),
                        Vy = -110.0 - _rng.NextDouble() * 140.0,
                        Radius = 1.8 + _rng.NextDouble() * 2.4,
                        Opacity = 0.92,
                        SwayPhase = _rng.NextDouble() * 6.28,
                        SwaySpeed = 2.0,
                        IsFlung = true
                    });
                }
            }

            if (plow.X > plow.EndX)
            {
                _plows.RemoveAt(pIdx);
            }
        }
    }

    private void UpdateSantaAndPresents(double dt, AppSettings settings)
    {
        if (settings.Enabled && !_santa.Active)
        {
            _santaTimer -= dt;
            if (_santaTimer <= 0)
            {
                _santaTimer = 50.0 + _rng.NextDouble() * 45.0;
                SummonSanta(settings.EnableSounds);
            }
        }

        if (_santa.Active)
        {
            _santa.X += _santa.Speed * dt;
            _santa.BobPhase += dt * 4.5;
            _santa.DropCooldown -= dt;

            // Golden magic trail behind the sleigh
            if (_rng.NextDouble() < 0.65 && _flakes.Count < 950)
            {
                _flakes.Add(new Snowflake
                {
                    X = _santa.X - 38.0 + (_rng.NextDouble() - 0.5) * 20.0,
                    Y = _santa.Y + Math.Sin(_santa.BobPhase) * 9.0 + (_rng.NextDouble() - 0.5) * 14.0,
                    Vx = -30.0 + (_rng.NextDouble() - 0.5) * 30.0,
                    Vy = 15.0 + _rng.NextDouble() * 35.0,
                    Radius = 2.0 + _rng.NextDouble() * 2.2,
                    Opacity = 0.9,
                    SwayPhase = 0,
                    SwaySpeed = 2.5,
                    IsFlung = true
                });
            }

            if (_santa.DropCooldown <= 0 && _santa.X > 40 && _santa.X < _width - 40)
            {
                _santa.DropCooldown = 0.55 + _rng.NextDouble() * 0.70;
                _presents.Add(new GiftPresent
                {
                    X = _santa.X,
                    Y = _santa.Y + 16.0,
                    Vx = _santa.Speed * 0.18 + (_rng.NextDouble() - 0.5) * 45.0,
                    Vy = 25.0,
                    Angle = (_rng.NextDouble() - 0.5) * 0.4,
                    Spin = (_rng.NextDouble() - 0.5) * 3.5,
                    ColorVariant = _rng.Next(3)
                });
            }

            if (_santa.X > _width + 420.0)
                _santa.Active = false;
        }

        // Update Clash-of-Clans-style spell shockwave rings
        for (int i = _blastRings.Count - 1; i >= 0; i--)
        {
            var r = _blastRings[i];
            r.Radius += 280.0 * dt;
            r.Opacity = Math.Max(0, 1.0 - r.Radius / r.MaxRadius);
            if (r.Radius >= r.MaxRadius)
                _blastRings.RemoveAt(i);
        }

        for (int i = _presents.Count - 1; i >= 0; i--)
        {
            var p = _presents[i];
            p.Vy += 340.0 * dt;
            p.X += p.Vx * dt;
            p.Y += p.Vy * dt;
            p.Angle += p.Spin * dt;

            if (p.Y >= _pileBaselineY - 8.0)
            {
                // BLAST with snow physics + crater in bottom snow pile!
                int centerB = Math.Clamp((int)(p.X / BucketWidth), 0, _bottomPile.Length - 1);
                for (int b = Math.Max(0, centerB - 8); b <= Math.Min(_bottomPile.Length - 1, centerB + 8); b++)
                {
                    double dist = Math.Abs(b - centerB);
                    if (dist < 4)
                        _bottomPile[b] = Math.Max(0, _bottomPile[b] - 8.0 * (1.0 - dist / 4.0));
                    else if (settings.PileAtBottom)
                        _bottomPile[b] = Math.Min(settings.MaxPileHeight, _bottomPile[b] + 3.5);
                }

                for (int k = 0; k < 38 && _flakes.Count < 950; k++)
                {
                    double ang = -Math.PI * (0.08 + _rng.NextDouble() * 0.84);
                    double spd = 140.0 + _rng.NextDouble() * 260.0;
                    _flakes.Add(new Snowflake
                    {
                        X = p.X + (_rng.NextDouble() - 0.5) * 18.0,
                        Y = _pileBaselineY - 8.0,
                        Vx = Math.Cos(ang) * spd,
                        Vy = Math.Sin(ang) * spd,
                        Radius = 2.2 + _rng.NextDouble() * 3.4,
                        Opacity = 0.98,
                        SwayPhase = _rng.NextDouble() * 6.28,
                        SwaySpeed = 2.5,
                        IsFlung = true
                    });
                }

                _blastRings.Add(new BlastRing
                {
                    X = p.X,
                    Y = _pileBaselineY - 6.0,
                    Radius = 8.0,
                    MaxRadius = 115.0,
                    Opacity = 1.0,
                    ColorVariant = p.ColorVariant
                });

                SoundService.PlayPresentBlast(settings.EnableSounds);
                _presents.RemoveAt(i);
            }
        }
    }

    private void UpdateHangingStar(
        double dt,
        AppSettings settings,
        double cursorX,
        double cursorY,
        bool cursorOnThisMonitor,
        double cursorVx,
        double cursorVy)
    {
        if (!settings.EnableHangingStar || _width <= 120) return;

        _star.TwinklePhase += dt * 3.5;
        _star.GlowBoost = Math.Max(0, _star.GlowBoost - dt * 1.4);

        double starX = _star.AnchorX + Math.Sin(_star.Angle) * _star.Length;
        double starY = Math.Cos(_star.Angle) * _star.Length;

        if (cursorOnThisMonitor)
        {
            double dx = cursorX - starX;
            double dy = cursorY - starY;
            if (dx * dx + dy * dy < 34.0 * 34.0)
            {
                double kick = Math.Clamp(cursorVx * 0.012, -8.0, 8.0);
                if (Math.Abs(kick) > 0.3)
                {
                    _star.AngularVel += kick * dt * 10.0;
                    _star.GlowBoost = 1.0;

                    for (int k = 0; k < 2 && _flakes.Count < 950; k++)
                    {
                        _flakes.Add(new Snowflake
                        {
                            X = starX + (_rng.NextDouble() - 0.5) * 12.0,
                            Y = starY + (_rng.NextDouble() - 0.5) * 12.0,
                            Vx = (_rng.NextDouble() - 0.5) * 90.0,
                            Vy = 20.0 + _rng.NextDouble() * 60.0,
                            Radius = 1.8 + _rng.NextDouble() * 1.6,
                            Opacity = 0.98,
                            SwayPhase = 0,
                            SwaySpeed = 3.0,
                            IsFlung = true
                        });
                    }
                }
            }
        }

        // Pendulum physics + subtle wind push
        double windTorque = settings.Wind * 1.2;
        double accel = -14.0 * Math.Sin(_star.Angle) + windTorque - _star.AngularVel * 1.3;
        _star.AngularVel += accel * dt;
        _star.Angle = Math.Clamp(_star.Angle + _star.AngularVel * dt, -1.05, 1.05);
    }

    private void UpdateIcicles(
        double dt,
        AppSettings settings,
        double cursorX,
        double cursorY,
        bool cursorOnThisMonitor,
        double cursorVx,
        double cursorVy)
    {
        if (!settings.EnableIcicles)
        {
            _icicles.Clear();
            return;
        }

        // Grow icicles faster when the user is idle (> 4s), or slowly while snowing
        double growthMult = _idleSeconds > 4.0 ? 2.8 : (settings.Enabled ? 0.55 : 0.0);
        if (growthMult > 0 && _icicles.Count < 42)
        {
            _icicleSpawnTimer += dt * growthMult;
            if (_icicleSpawnTimer >= 0.85)
            {
                _icicleSpawnTimer = 0;
                double x = 16.0 + _rng.NextDouble() * Math.Max(40.0, _width - 32.0);
                _icicles.Add(new Icicle
                {
                    X = x,
                    Width = 5.0 + _rng.NextDouble() * 8.0,
                    Length = 2.0,
                    MaxLength = 24.0 + _rng.NextDouble() * 52.0,
                    Opacity = 0.65 + _rng.NextDouble() * 0.3,
                    Detached = false,
                    Y = 0,
                    Vy = 0
                });
            }
        }

        double cursorSpeed = Math.Sqrt(cursorVx * cursorVx + cursorVy * cursorVy);
        for (int i = _icicles.Count - 1; i >= 0; i--)
        {
            var ic = _icicles[i];
            if (!ic.Detached)
            {
                if (growthMult > 0 && ic.Length < ic.MaxLength)
                {
                    ic.Length = Math.Min(ic.MaxLength, ic.Length + (3.2 + _rng.NextDouble() * 2.5) * growthMult * dt);
                }

                // Detach if cursor swipes near top edge or if fully grown & random snap
                bool hitByCursor = cursorOnThisMonitor && cursorY <= ic.Length + 12.0 && Math.Abs(cursorX - ic.X) < 24.0 && cursorSpeed > 40.0;
                if (hitByCursor || (ic.Length >= ic.MaxLength && _rng.NextDouble() < 0.004))
                {
                    ic.Detached = true;
                    ic.Vy = 30.0;
                }
            }
            else
            {
                ic.Vy += 680.0 * dt;
                ic.Y += ic.Vy * dt;

                if (ic.Y + ic.Length >= _pileBaselineY)
                {
                    // Shatter into ice sparkles!
                    for (int k = 0; k < 6 && _flakes.Count < 850; k++)
                    {
                        _flakes.Add(new Snowflake
                        {
                            X = ic.X + (_rng.NextDouble() - 0.5) * 14.0,
                            Y = _pileBaselineY - 4.0,
                            Vx = (_rng.NextDouble() - 0.5) * 140.0,
                            Vy = -80.0 - _rng.NextDouble() * 120.0,
                            Radius = 1.5 + _rng.NextDouble() * 1.8,
                            Opacity = 0.95,
                            SwayPhase = 0,
                            SwaySpeed = 3.0,
                            IsFlung = true
                        });
                    }
                    _icicles.RemoveAt(i);
                }
            }
        }
    }

    private void UpdateSnowballs(
        double dt,
        double cursorX,
        double cursorY,
        bool cursorOnThisMonitor,
        double cursorVx,
        double cursorVy)
    {
        for (int i = _snowballs.Count - 1; i >= 0; i--)
        {
            var b = _snowballs[i];
            if (b.Y < _pileBaselineY - b.Radius * 0.7)
            {
                b.Vy += 520.0 * dt;
                b.Y += b.Vy * dt;
                if (b.Y >= _pileBaselineY - b.Radius * 0.7)
                {
                    b.Y = _pileBaselineY - b.Radius * 0.7;
                    b.Vy = 0;
                }
            }
            else
            {
                b.Y = _pileBaselineY - b.Radius * 0.7;
            }

            // Cursor pushes/rolls snowballs!
            if (cursorOnThisMonitor)
            {
                double dx = b.X - cursorX;
                double dy = b.Y - cursorY;
                double dist = Math.Sqrt(dx * dx + dy * dy);
                if (dist < b.Radius + 34.0 && dist > 0.5)
                {
                    b.Vx += Math.Clamp(cursorVx * 0.55 + (dx / dist) * 110.0, -260.0, 260.0) * dt * 6.5;
                }
            }

            // Gentle magnetic pull toward nearby snowballs so 3 balls combine easily
            for (int j = 0; j < _snowballs.Count; j++)
            {
                if (i == j) continue;
                double sdx = _snowballs[j].X - b.X;
                if (Math.Abs(sdx) < 95.0 && Math.Abs(sdx) > 8.0)
                {
                    b.Vx += Math.Sign(sdx) * 48.0 * dt;
                }
            }

            b.X += b.Vx * dt;
            b.Vx *= Math.Pow(0.25, dt); // friction

            // Rolling grows the snowball slightly up to 22px
            if (Math.Abs(b.Vx) > 15.0 && b.Radius < 22.0)
            {
                b.Radius = Math.Min(22.0, b.Radius + Math.Abs(b.Vx) * 0.006 * dt);
            }

            if (b.X < b.Radius + 10) { b.X = b.Radius + 10; b.Vx = Math.Abs(b.Vx) * 0.5; }
            if (b.X > _width - b.Radius - 10) { b.X = _width - b.Radius - 10; b.Vx = -Math.Abs(b.Vx) * 0.5; }
        }

        // If 3 snowballs cluster together (within 78px), merge them into a Snowman!
        if (_snowballs.Count >= 3)
        {
            for (int i = 0; i < _snowballs.Count; i++)
            {
                var anchor = _snowballs[i];
                var group = new List<int> { i };
                for (int j = 0; j < _snowballs.Count; j++)
                {
                    if (i != j && Math.Abs(_snowballs[j].X - anchor.X) < 78.0)
                        group.Add(j);
                }
                if (group.Count >= 3)
                {
                    double avgX = 0;
                    double avgR = 0;
                    for (int k = 0; k < 3; k++)
                    {
                        avgX += _snowballs[group[k]].X;
                        avgR += _snowballs[group[k]].Radius;
                    }
                    avgX /= 3.0;
                    avgR /= 3.0;

                    var toRemoveIdx = group.Take(3).OrderByDescending(idx => idx).ToList();
                    foreach (int idx in toRemoveIdx)
                        _snowballs.RemoveAt(idx);

                    double scale = Math.Clamp(avgR / 10.5, 0.95, 1.55);
                    SpawnSnowman(avgX, scale);

                    // Celebration snow puff!
                    for (int k = 0; k < 14 && _flakes.Count < 950; k++)
                    {
                        _flakes.Add(new Snowflake
                        {
                            X = avgX + (_rng.NextDouble() - 0.5) * 24.0,
                            Y = _pileBaselineY - 24.0,
                            Vx = (_rng.NextDouble() - 0.5) * 140.0,
                            Vy = -90.0 - _rng.NextDouble() * 120.0,
                            Radius = 2.0 + _rng.NextDouble() * 2.0,
                            Opacity = 0.95,
                            SwayPhase = 0,
                            SwaySpeed = 2.0,
                            IsFlung = true
                        });
                    }
                    break;
                }
            }
        }
    }

    private void UpdateGingerbreadMen(double dt, double cursorX, double cursorY, bool cursorOnThisMonitor)
    {
        for (int i = 0; i < _gingerbreadMen.Count; i++)
        {
            var g = _gingerbreadMen[i];
            g.Y = _pileBaselineY;
            if (g.WaveTimer > 0) g.WaveTimer = Math.Max(0, g.WaveTimer - dt);

            g.WanderTimer -= dt;
            if (g.WanderTimer <= 0)
            {
                g.WanderTimer = 2.2 + _rng.NextDouble() * 3.5;
                g.TargetX = Math.Clamp(g.X + (_rng.NextDouble() - 0.5) * 240.0, 35.0, Math.Max(50.0, _width - 35.0));
            }

            double dx = g.TargetX - g.X;
            if (Math.Abs(dx) > 3.0)
            {
                g.X += Math.Sign(dx) * Math.Min(Math.Abs(dx), 44.0 * dt);
                g.HopPhase += dt * 15.0;
            }
            else
            {
                g.HopPhase = 0;
            }

            if (cursorOnThisMonitor && Math.Abs(cursorX - g.X) < 40 && Math.Abs(cursorY - (g.Y - 20)) < 40)
            {
                g.WaveTimer = 1.0;
            }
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
