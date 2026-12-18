using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;

namespace Santa {
sealed class Settings {
    public int Size = 100, Trail = 115, Window = 750;
    public bool Labels = true;
    public string PathName { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "雪铃.ini"); } }

    public void Read() {
        try {
            if (!File.Exists(PathName)) return;
            foreach (var line in File.ReadAllLines(PathName)) {
                var pair = line.Split('=');
                int n;
                if (pair.Length != 2 || !int.TryParse(pair[1], out n)) continue;
                switch (pair[0]) {
                    case "Size": Size = Math.Max(60, Math.Min(n, 160)); break;
                    case "Trail": Trail = Math.Max(40, Math.Min(n, 180)); break;
                    case "ComboMs": Window = Math.Max(350, Math.Min(n, 1200)); break;
                    case "Labels": Labels = n != 0; break;
                }
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    public bool Write() {
        try {
            File.WriteAllLines(PathName, new[] {
                "Size=" + Size,
                "Trail=" + Trail,
                "ComboMs=" + Window,
                "Labels=" + (Labels ? 1 : 0)
            });
            return true;
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return false;
    }
}

enum Move { Gift, Candy, Bell, Tree, Chimney, Burst }

class Strike {
    public Move Kind;
    public Point Target;
    public PointF From;
    public float Face, Scale, Impact, Duration;
    public double Start;
    public int Count;
    public bool Text = true;
    public Rectangle Screen;
    public int Color { get { return Palette[(int)Kind]; } }
    // Festive palette: Crimson-Gold, Peppermint-Mint, Bell-Gold, Pine-Emerald, Chimney-Coral, Burst-Amber
    static readonly int[] Palette = { 0xff5a68, 0x62f2c8, 0xffd858, 0x6ee88a, 0xff7b66, 0xffb648 };
    public string Label { get { return Kind == Move.Chimney ? "右" : Kind == Move.Burst ? "礼" : "*" + Count; } }
}

struct TrailDot {
    public float X, Y, Vx, Vy, Size, Spin, Life, MaxLife, Phase;
    public bool Gold;
    public float Scale;
}

class Pose {
    public float Run, Stride, Pitch, Bob;
    public float Flow;          // 0..1.35 wind blowback for beard & hat pom-pom
    public float Toss;          // 0..1 Santa gift-throwing arm wave
    public float Heat;          // 0..1 charge intensity (shaking bell & swelling sack)
    public float IdleMode;      // 0 = active, 1 = nibbling gingerbread, 2 = snoozing Zzz
    public float IdleTime;      // seconds spent in current idle state
    public float WakePop;       // 0..1 sudden wake-up bounce
    public float Hop;           // vertical hop when launching gift/chimney
    public int Accent = 0xffd858;
}

class Motion {
    public readonly Settings Pref;
    public readonly List<Strike> Hits = new List<Strike>();
    public readonly List<TrailDot> Trail = new List<TrailDot>();
    public PointF Pos;
    public Point Cursor;
    public float Face = 1, Scale = 1, Run, Stride, Heat;
    public Pose Body = new Pose();
    public Strike Action;
    public float Age;
    public bool Held;
    public double HoldStart;
    public int Count;

    Point origin, lastCursor;
    double last = -1, lastHit = -10, lastMoveTime = 0, wakeTime = -10;
    float vx, vy, flowVel, trailAccum;
    int seed = 17;
    bool wasIdle;
    public const float Hold = .28f;

    public Motion(Settings settings) { Pref = settings; }

    public void Reset() {
        Hits.Clear();
        Trail.Clear();
        Held = false;
        Action = null;
        Count = 0;
        Run = Heat = vx = vy = flowVel = trailAccum = 0;
        Body = new Pose();
        last = -1;
        lastHit = -10;
        lastMoveTime = 0;
        wakeTime = -10;
        wasIdle = false;
    }

    float NextRand() {
        seed = unchecked(seed * 1664525 + 1013904223);
        return ((seed >> 8) & 0xFFFF) / 65535f;
    }

    public void Down(Point pt, double time) {
        if (Held) return;
        HoldStart = time;
        Held = true;
        origin = pt;
        WakeIfIdle(time);
    }

    public void Up(Point pt, double time, Rectangle bounds, float dpi) {
        if (!Held) return;
        Held = false;
        WakeIfIdle(time);
        if (time - HoldStart >= Hold) {
            Trigger(Move.Burst, pt, time, bounds, dpi, 0);
        } else {
            int n = time - lastHit <= Pref.Window / 1000.0 ? Count + 1 : 1;
            Trigger((Move)((n - 1) % 4), origin, time, bounds, dpi, n);
        }
    }

    public void Right(Point pt, double time, Rectangle bounds, float dpi) {
        Held = false;
        WakeIfIdle(time);
        Trigger(Move.Chimney, pt, time, bounds, dpi, 0);
    }

    void WakeIfIdle(double time) {
        if (wasIdle) {
            wakeTime = time;
            wasIdle = false;
        }
        lastMoveTime = time;
    }

    float Side(Point p, Rectangle b, float s) {
        if (p.X - b.Left < 118 * s) return -1;
        if (b.Right - p.X < 118 * s) return 1;
        if (last >= 0 && (p.X - Pos.X) * Face < -18 * s) return -Face;
        return Face;
    }

    static PointF Anchor(Point p, Rectangle b, float s, float dir, float dx, float dy) {
        return new PointF(
            Art.Clamp(p.X - dir * dx * s, b.Left + 62 * s, b.Right - 62 * s),
            Art.Clamp(p.Y + dy * s, b.Top + 62 * s, b.Bottom - 26 * s));
    }

    void Trigger(Move move, Point pt, double t, Rectangle screen, float dpi, int n) {
        Count = n;
        lastHit = n > 0 ? t : -10;
        float s = dpi * Pref.Size / 100f;
        float dir = Side(pt, screen, s);
        Face = dir;
        bool chimney = move == Move.Chimney, burst = move == Move.Burst;
        float impact = burst ? .09f : chimney ? .16f : .11f;
        foreach (var h in Hits) {
            if ((Math.Abs(h.Target.X - pt.X) < 88 * s && Math.Abs(h.Target.Y - pt.Y) < 58 * s) || n > 1)
                h.Text = false;
        }
        // Launch point starts from Santa's gift sack inside the sleigh
        var launchFrom = new PointF(Pos.X - dir * 16 * s, Pos.Y - 22 * s);
        Action = new Strike {
            Kind = move,
            Start = t,
            Count = n,
            Scale = s,
            From = launchFrom,
            Target = pt,
            Face = dir,
            Screen = screen,
            Impact = impact,
            Duration = impact + (burst ? .52f : chimney ? .48f : move == Move.Tree ? .44f : .32f)
        };
        if (Hits.Count >= 9) Hits.RemoveAt(0);
        Hits.Add(Action);
    }

    static float Follow(float now, float to, ref float v, float speed, float dt) {
        float d = now - to, delta = v + speed * d, decay = (float)Math.Exp(-speed * dt);
        v = (v - speed * delta * dt) * decay;
        return to + (d + delta * dt) * decay;
    }

    void EmitTrail(float speedNorm, float dt) {
        // Sleigh tail emitter position in world coordinates (right off the rear runners & gift sack)
        float tailX = Pos.X - Face * 50 * Scale;
        float tailY = Pos.Y - 4 * Scale;
        float density = Pref.Trail / 100f;
        // Longer path retention (~1.65s to ~2.75s depending on Trail slider)
        float lifeScale = 0.80f + 0.62f * density;
        // Emit proportional to movement speed so the ribbon traces the exact sleigh path cleanly
        float rate = (speedNorm > 0.03f ? (22f + 62f * speedNorm) : (Held ? 16f : 0f)) * Math.Min(1.6f, 0.55f + 0.58f * density);
        trailAccum += rate * dt;
        int maxCount = (int)(220 * Math.Max(0.6f, density));
        while (trailAccum >= 1f) {
            trailAccum -= 1f;
            if (Trail.Count >= maxCount) Trail.RemoveAt(0);
            bool gold = NextRand() < 0.36f;
            float spreadY = (NextRand() - 0.5f) * 18f * Scale;
            float spreadX = (NextRand() - 0.5f) * 10f * Scale;
            float life = (gold ? (1.40f + NextRand() * 0.80f) : (1.70f + NextRand() * 0.90f)) * lifeScale;
            Trail.Add(new TrailDot {
                X = tailX + spreadX,
                Y = tailY + spreadY,
                Vx = (-Face * (4f + NextRand() * 10f) + (NextRand() - 0.5f) * 7f) * Scale,
                Vy = (6f + NextRand() * 13f) * Scale,
                Size = (gold ? (1.6f + NextRand() * 2.1f) : (2.1f + NextRand() * 2.8f)) * Scale,
                Spin = NextRand() * 360f,
                Life = 0f,
                MaxLife = life,
                Phase = NextRand() * 6.28318f,
                Gold = gold,
                Scale = Scale
            });
        }
    }

    public void Step(Point pt, double time, Rectangle screen, float dpi) {
        float dt = last < 0 ? 0 : Art.Clamp((float)(time - last), 0, .09f);
        if (last < 0) {
            lastCursor = pt;
            lastMoveTime = time;
        }
        Cursor = pt;

        // Detect cursor movement for idle timer (4.2s stationary -> gingerbread -> Zzz)
        int mdx = pt.X - lastCursor.X, mdy = pt.Y - lastCursor.Y;
        if (mdx * mdx + mdy * mdy > 9) {
            lastCursor = pt;
            WakeIfIdle(time);
        }

        // Prune expired hit animations
        for (int i = Hits.Count - 1; i >= 0; i--)
            if (time - Hits[i].Start > Hits[i].Impact + 1.15) Hits.RemoveAt(i);

        // Update snow + golden stardust trail particles
        for (int i = Trail.Count - 1; i >= 0; i--) {
            var d = Trail[i];
            d.Life += dt;
            if (d.Life >= d.MaxLife) { Trail.RemoveAt(i); continue; }
            float sway = Art.Sin(time * 2.4 + d.Phase) * 9f * d.Scale;
            d.X += (d.Vx + sway) * dt;
            d.Y += d.Vy * dt;
            d.Vx *= (float)Math.Exp(-2.2f * dt);
            d.Spin += (d.Gold ? 45f : 32f) * dt;
            Trail[i] = d;
        }

        float held = Held ? (float)(time - HoldStart) : 0;
        Heat = held >= Hold ? .16f + .84f * Art.Clamp((held - Hold) / .95f) : 0;

        if (Action != null) {
            Age = (float)(time - Action.Start);
            if (Age > Action.Duration || Heat > 0) Action = null;
        }

        Scale = dpi * Pref.Size / 100f;
        if (Action == null) Face = Side(pt, screen, Scale);

        var dest = Anchor(pt, screen, Scale, Face, Held ? 92 : 98, Held ? 24 : 38);
        float dx = dest.X - Pos.X, dy = dest.Y - Pos.Y;
        if (last < 0 || dx * dx + dy * dy > 1100 * 1100 * Scale * Scale) {
            Pos = dest;
            vx = vy = 0;
        } else {
            float stiff = Held ? 22f : 15f;
            Pos.X = Follow(Pos.X, dest.X, ref vx, stiff, dt);
            Pos.Y = Follow(Pos.Y, dest.Y, ref vy, stiff, dt);
        }

        float speed = (float)Math.Sqrt(vx * vx + vy * vy) / Math.Max(0.4f, Scale);
        float speedNorm = Art.Clamp(speed / 520f);
        Run = Art.Mix(Run, speedNorm, Art.Clamp(dt * 12f));
        Stride += dt * (4.5f + Math.Min(speed / 42f, 16f));

        // Physics spring for beard & hat wind blowback (faster -> trails further back!)
        float targetFlow = Art.Clamp(speed / 340f, 0f, 1.35f) + (Action != null ? 0.25f : 0f);
        Body.Flow = Follow(Body.Flow, targetFlow, ref flowVel, 11f, dt);
        Body.Flow = Art.Clamp(Body.Flow, 0f, 1.45f);

        // Sleigh pitch follows vertical motion & gentle air glide
        float targetPitch = Art.Clamp((vy / Math.Max(0.4f, Scale)) * 0.028f - Run * 4.5f, -18f, 16f);
        Body.Pitch = Art.Mix(Body.Pitch, targetPitch, Art.Clamp(dt * 10f));
        Body.Bob = Art.Sin(time * 3.1) * (2.2f + Run * 2.4f);
        Body.Run = Run;
        Body.Stride = Stride;
        Body.Heat = Heat;

        // Action throw & hop animation
        if (Action != null) {
            float u = Art.Clamp(Age / Math.Max(0.05f, Action.Impact));
            float after = Art.Clamp((Age - Action.Impact) / Math.Max(0.1f, Action.Duration - Action.Impact));
            Body.Toss = u < 1 ? Art.Ease(u) : (1f - Art.Ease(after));
            Body.Hop = (Action.Kind == Move.Chimney ? 14f : 7f) * 4f * u * (1f - u);
            Body.Accent = Action.Color;
        } else {
            Body.Toss = Art.Mix(Body.Toss, 0f, Art.Clamp(dt * 14f));
            Body.Hop = Art.Mix(Body.Hop, 0f, Art.Clamp(dt * 14f));
            Body.Accent = 0xffd858;
        }

        // Idle detection: 4.2s -> nibble gingerbread cookie; 9.5s -> cozy Zzz nap
        double idleSec = time - lastMoveTime;
        if (!Held && Action == null && Run < 0.03f && idleSec >= 4.2) {
            wasIdle = true;
            float phase = (float)(idleSec - 4.2);
            // Cycle: 0..5.2s eating gingerbread, 5.2..13s snoozing Zzz, repeat gently
            float mod = phase % 13.0f;
            if (mod < 5.2f) {
                Body.IdleMode = 1f;
                Body.IdleTime = mod;
            } else {
                Body.IdleMode = 2f;
                Body.IdleTime = mod - 5.2f;
            }
        } else {
            Body.IdleMode = 0f;
            Body.IdleTime = 0f;
        }

        float wakeAge = (float)(time - wakeTime);
        Body.WakePop = (wakeAge >= 0 && wakeAge < 0.36f) ? Art.Sin((wakeAge / 0.36f) * Math.PI) : 0f;

        if (dt > 0) EmitTrail(speedNorm, dt);
        last = time;
    }
}
}
