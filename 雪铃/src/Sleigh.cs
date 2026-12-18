using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Santa {
static partial class Art {
    static readonly Color Ink = C(0x261624);

    // Draws Santa driving a mini Rudolph-pulled sleigh centered around (0, 0), facing right (+X).
    public static void SantaSleigh(Graphics g, Pose p, float t, Bitmap noseGlow, Bitmap bellGlow) {
        var st = g.Save();
        float wakeJump = p.WakePop * 8f;
        g.TranslateTransform(0, p.Bob - p.Hop - wakeJump);
        g.RotateTransform(p.Pitch);

        // Soft floating shadow when close to ground/idle
        Oval(g, C(0x0b1024, 58), -52, 16, 108, 7);

        // 1. Reindeer Rudolph in front (+28 .. +62)
        DrawReindeer(g, p, t, noseGlow);

        // 2. Golden reins connecting Rudolph's collar to Santa's hand
        float handX = 0f + p.Toss * 9f;
        float handY = -12f - p.Toss * 7f;
        float collarX = 36f;
        float collarY = -13f + Art.Sin(p.Stride) * (1.2f + p.Run * 2f);
        float sag = 6f - p.Run * 4.5f;
        Curve(g, C(0x6e3d12, 180), 2.4f, handX, handY, (handX + collarX) * 0.5f, (handY + collarY) * 0.5f + sag, collarX - 6, collarY + 3, collarX, collarY);
        Curve(g, C(0xf7cf68, 235), 1.25f, handX, handY, (handX + collarX) * 0.5f, (handY + collarY) * 0.5f + sag, collarX - 6, collarY + 3, collarX, collarY);

        // 3. Red-and-Gold Sleigh + Gift Sack + Santa (-52 .. +14)
        DrawSleighAndSanta(g, p, t, bellGlow);

        // 4. Cute wake-up sparkle pop when disturbed from nap
        if (p.WakePop > 0.05f) {
            int wa = (int)(240 * p.WakePop);
            Star(g, C(0xfff199, wa), -14, -46 - p.WakePop * 6, 7 * p.WakePop);
            Line(g, C(0xffe066, wa), 2.2f, -2, -45, 3, -52);
            Line(g, C(0xffe066, wa), 2.2f, 5, -40, 12, -44);
        }

        // 5. Floating "Z z z" bubbles when snoozing (IdleMode == 2)
        if (p.IdleMode > 1.5f) {
            DrawSnoozeZzz(g, p.IdleTime);
        }

        g.Restore(st);
    }

    static void DrawReindeer(Graphics g, Pose p, float t, Bitmap noseGlow) {
        var rs = g.Save();
        bool sleeping = p.IdleMode > 1.5f;
        float gallop = p.Run;
        float bob = sleeping ? Art.Sin(t * 2.1) * 0.8f : Art.Sin(p.Stride) * (1.3f + gallop * 3.2f);
        float tilt = sleeping ? 6f : (-gallop * 9f + Art.Cos(p.Stride) * (1.5f + gallop * 5.5f));
        g.TranslateTransform(36, -6 + bob);
        g.RotateTransform(tilt);

        Color coat = C(0xa86438);
        Color coatDark = C(0x7c4422);
        Color belly = C(0xe2b384);
        Color hoof = C(0x2d1b16);

        // Back legs (behind body)
        float legA = sleeping ? 0.1f : Art.Sin(p.Stride) * (0.18f + gallop * 0.85f);
        float legB = sleeping ? -0.1f : Art.Sin(p.Stride + 2.4f) * (0.18f + gallop * 0.85f);
        DrawLeg(g, -9, 4, legB, coatDark, hoof);
        DrawLeg(g, 8, 4, legA, coatDark, hoof);

        // Fluffy white upturned tail
        Oval(g, Ink, -17, -6, 7.5f, 6.5f);
        Oval(g, C(0xfff6ea), -16, -5.2f, 5.8f, 5f);

        // Reindeer body
        Oval(g, Ink, -14.5f, -7.5f, 29, 15);
        using (var b = new LinearGradientBrush(new PointF(-12, -7), new PointF(12, 8), C(0xb87040), coatDark))
            g.FillEllipse(b, -13.3f, -6.4f, 26.6f, 12.8f);
        Oval(g, belly, -7, 0.5f, 15, 5.2f);

        // Front legs (in front of body)
        DrawLeg(g, -7, 5, -legA, coat, hoof);
        DrawLeg(g, 9, 5, -legB, coat, hoof);

        // Neck & head
        var hs = g.Save();
        float headNod = sleeping ? 18f + Art.Sin(t * 2.1) * 3f : Art.Sin(p.Stride * 0.5f) * 3.5f - gallop * 5f;
        g.TranslateTransform(11, -5);
        g.RotateTransform(headNod);

        // Neck
        Poly(g, coat, Ink, 1.8f, -4, 3, 2, -10, 8, -8, 4, 4);

        // Red festive collar + jingle bell
        Line(g, Ink, 4.8f, -1.5f, -1.5f, 5.5f, -3.5f);
        Line(g, C(0xd92132), 2.8f, -1.5f, -1.5f, 5.5f, -3.5f);
        float bellSwing = Art.Sin(t * (6 + gallop * 12)) * 1.4f;
        Oval(g, Ink, 4.2f + bellSwing, -3.5f, 5.6f, 5.6f);
        Oval(g, C(0xffde66), 4.9f + bellSwing, -2.8f, 4.2f, 4.2f);
        Oval(g, C(0xffffff, 210), 5.6f + bellSwing, -2.1f, 1.4f, 1.2f);

        // Antlers (branching silhouette)
        Color antler = C(0x5d371f);
        Color antlerHi = C(0x825132);
        Line(g, antler, 2.3f, 2, -14, -1, -24);
        Line(g, antler, 1.7f, 0.5f, -19, -4.5f, -22);
        Line(g, antler, 1.7f, 0, -21, 3.5f, -25.5f);
        Line(g, antlerHi, 2.1f, 5.5f, -14.5f, 7.5f, -25);
        Line(g, antlerHi, 1.6f, 6.5f, -20, 11.5f, -22.5f);
        Line(g, antlerHi, 1.5f, 7f, -22, 4.5f, -26.5f);

        // Ear
        Oval(g, Ink, -2, -14.5f, 6.5f, 4f);
        Oval(g, coat, -1.2f, -13.8f, 5f, 2.8f);

        // Snout / Head
        Oval(g, Ink, -0.5f, -15.5f, 16.5f, 11.5f);
        using (var hb = new LinearGradientBrush(new PointF(0, -15), new PointF(15, -5), C(0xc27a48), coat))
            g.FillEllipse(hb, 0.5f, -14.5f, 14.5f, 9.6f);

        // Eye (closed cute arc when sleeping, bright catchlight when awake)
        if (sleeping) {
            Curve(g, Ink, 1.5f, 6.2f, -10.5f, 7.5f, -9.2f, 8.8f, -9.2f, 10f, -10.5f);
        } else {
            Oval(g, C(0x1b1018), 6.5f, -12.3f, 3.1f, 3.3f);
            Oval(g, C(0xffffff), 7.6f, -11.9f, 1.1f, 1.1f);
        }

        // Glowing ruby-red Rudolph nose!
        float pulse = 0.85f + 0.15f * Art.Sin(t * 7.5);
        if (noseGlow != null) {
            float nr = 10.5f * pulse;
            g.DrawImage(noseGlow, 15.2f - nr, -9.8f - nr, nr * 2, nr * 2);
        }
        Oval(g, Ink, 12.6f, -12.4f, 5.6f, 5.6f);
        Oval(g, C(0xff2c3d), 13.3f, -11.7f, 4.2f, 4.2f);
        Oval(g, C(0xffc9cf, 220), 14.1f, -11.1f, 1.5f, 1.3f);

        g.Restore(hs);
        g.Restore(rs);
    }

    static void DrawLeg(Graphics g, float x, float y, float swing, Color coat, Color hoof) {
        float kx = x + swing * 8f;
        float ky = y + 6.5f - Math.Abs(swing) * 1.8f;
        float fx = kx + swing * 6f;
        float fy = ky + 6f - Math.Abs(swing) * 1.5f;
        Line(g, Ink, 4.2f, x, y, kx, ky);
        Line(g, Ink, 3.6f, kx, ky, fx, fy);
        Line(g, coat, 2.5f, x, y, kx, ky);
        Line(g, coat, 2.1f, kx, ky, fx, fy);
        Oval(g, hoof, fx - 1.8f, fy - 1.4f, 3.6f, 2.8f);
    }

    static void DrawSleighAndSanta(Graphics g, Pose p, float t, Bitmap bellGlow) {
        var ss = g.Save();
        g.TranslateTransform(-20, 0);

        // --- A. Gift Sack tucked behind Santa (swells & glows during Charge!) ---
        float swell = 1f + p.Heat * 0.36f + (p.Heat > 0 ? Art.Sin(t * 36) * 0.05f : 0f);
        var sackSt = g.Save();
        g.TranslateTransform(-19, -11);
        g.ScaleTransform(swell, swell);

        // Peeking gifts & candy cane from top of sack
        var gb = g.Save();
        g.TranslateTransform(-3, -15);
        g.RotateTransform(-16);
        Box(g, Ink, -7.5f, -7.5f, 15, 13, 2.5f);
        Box(g, C(0x2db86a), -6.3f, -6.3f, 12.6f, 10.6f, 1.8f);
        Line(g, C(0xffe066), 2.3f, 0, -6.3f, 0, 4.3f);
        Line(g, C(0xffe066), 2.1f, -6.3f, -1, 6.3f, -1);
        g.Restore(gb);

        // Mini candy cane peeking out
        Curve(g, Ink, 4.6f, 4, -10, 6, -21, 12, -22, 11, -16);
        Curve(g, C(0xffffff), 2.8f, 4, -10, 6, -21, 12, -22, 11, -16);
        Curve(g, C(0xe6293a), 1.4f, 5, -13, 6.5f, -19, 10, -21, 11, -17.5f);

        // Plump crimson sack body
        Oval(g, Ink, -14.5f, -13, 27, 25);
        using (var sb = new LinearGradientBrush(new PointF(-12, -12), new PointF(10, 12), C(0xcf2536), C(0x7c101d)))
            g.FillEllipse(sb, -13.2f, -11.7f, 24.4f, 22.4f);
        // Sack golden drawstring tie
        Line(g, C(0xffd75e), 2.2f, -6, -10.5f, 5, -10.5f);
        if (p.Heat > 0.05f && bellGlow != null) {
            float sr = 18f + p.Heat * 16f;
            g.DrawImage(bellGlow, -sr, -sr, sr * 2, sr * 2);
        }
        g.Restore(sackSt);

        // --- B. Santa Claus seated in sleigh ---
        var sc = g.Save();
        g.TranslateTransform(2, -12);
        bool eating = p.IdleMode > 0.5f && p.IdleMode < 1.5f;
        bool sleeping = p.IdleMode > 1.5f;
        float sway = Art.Sin(t * 3.4) * 1.6f;

        // Torso (crimson coat + white fur trim + black belt & gold buckle)
        Oval(g, Ink, -12.5f, -9, 25, 22);
        using (var cb = new LinearGradientBrush(new PointF(-10, -8), new PointF(10, 12), C(0xeb2b3e), C(0xa31220)))
            g.FillEllipse(cb, -11.2f, -7.8f, 22.4f, 19.6f);
        Line(g, C(0xfff9f0), 3.6f, 2, -6, 2, 10);
        Line(g, C(0x1f1422), 3.4f, -10, 3.5f, 10.5f, 3.5f);
        Box(g, C(0xffd858), -0.5f, 0.8f, 6.5f, 5.4f, 1.2f);
        Box(g, C(0x281624), 1.2f, 2.2f, 3.1f, 2.6f, 0.5f);

        // Head
        var hd = g.Save();
        float headTilt = sleeping ? 16f + Art.Sin(t * 2.0) * 3f : (-p.Flow * 4f + sway);
        g.TranslateTransform(1, -13);
        g.RotateTransform(headTilt);

        // Face
        Oval(g, Ink, -9.8f, -10.5f, 19.6f, 18.8f);
        Oval(g, C(0xffd7be), -8.6f, -9.3f, 17.2f, 16.4f);
        // Rosy cheeks
        Oval(g, C(0xff8484, 155), 3.2f, -1.8f, 4.4f, 3.1f);
        Oval(g, C(0xff8484, 115), -4.5f, -1.5f, 3.5f, 2.6f);

        // Eyes
        if (sleeping) {
            Curve(g, Ink, 1.5f, 1.5f, -3.8f, 3f, -2.3f, 4.5f, -2.3f, 5.8f, -3.8f);
        } else if (eating) {
            // Happy squinting ^ eye while munching gingerbread
            Curve(g, Ink, 1.6f, 1.8f, -3.5f, 3.4f, -5.6f, 4.8f, -5.6f, 6f, -3.5f);
        } else {
            Oval(g, Ink, 2.5f, -5.5f, 2.9f, 3.1f);
            Oval(g, C(0xffffff), 3.5f, -5.1f, 1.0f, 1.0f);
        }
        // Cute pink nose
        Oval(g, C(0xf58e88), 5.6f, -2.5f, 3.8f, 3.2f);

        // --- WIND-BLOWN WHITE BEARD (streams backward with speed `p.Flow`!) ---
        float flow = p.Flow;
        float flutter = Art.Sin(t * (11f + flow * 18f)) * (1.2f + flow * 3.8f);
        float bx = -2f - flow * 17f;
        float by = 11f - flow * 3.5f + flutter * 0.45f;

        using (var beard = new GraphicsPath()) {
            beard.AddBezier(7.5f, 0.5f, 9.5f, 6.5f, 3.5f - flow * 7f, 11.5f - flow * 2f, bx, by);
            beard.AddBezier(bx, by, bx - 5.5f - flow * 6f, by - 1.5f + flutter * 0.35f, -8.5f - flow * 9f, 5.5f + flutter * 0.2f, -8.5f, -1.5f);
            beard.AddBezier(-8.5f, -1.5f, -2f, 1.5f, 3f, 1.5f, 7.5f, 0.5f);
            beard.CloseFigure();
            using (var br = new LinearGradientBrush(new PointF(6, -1), new PointF(bx - 4, by), C(0xffffff), C(0xe2eefc)))
                g.FillPath(br, beard);
            using (var pen = Stroke(Ink, 1.6f))
                g.DrawPath(pen, beard);
        }
        // Extra wind wisps on beard when moving fast!
        if (flow > 0.22f) {
            float wAlpha = Art.Clamp((flow - 0.22f) / 0.65f);
            int ba = (int)(225 * wAlpha);
            Curve(g, C(0xffffff, ba), 2.8f, -4, 4, -10 - flow * 8, 6 + flutter * 0.3f, -15 - flow * 14, 4 - flutter * 0.4f, -18 - flow * 19, 6 + flutter * 0.5f);
            Curve(g, C(0xdcebfa, ba), 1.8f, -2, 8, -8 - flow * 7, 10 - flutter * 0.3f, -14 - flow * 12, 9 + flutter * 0.35f, -16 - flow * 16, 11 - flutter * 0.3f);
        }
        // Mustache puffs
        Oval(g, C(0xffffff), 1.5f, -0.5f, 6.2f, 3.5f);
        Oval(g, C(0xffffff), -2.5f, -0.2f, 5.5f, 3.3f);

        // --- WIND-BLOWN SANTA HAT + POM-POM (trails further back with speed `p.Flow`!) ---
        float tipX = -15f - flow * 22f;
        float tipY = -12.5f - flow * 4.5f + flutter * 0.85f;
        float midX = -4f - flow * 10f;
        float midY = -20.5f + flow * 0.8f + flutter * 0.35f;

        using (var hat = new GraphicsPath()) {
            hat.AddBezier(-8.8f, -7.5f, -7.5f, -17.5f, 2f, -19.5f, 8.2f, -8.5f);
            hat.AddBezier(8.2f, -8.5f, 3.5f, -14f, midX, midY, tipX, tipY);
            hat.AddBezier(tipX, tipY, tipX + 2.5f, tipY + 5.5f, -6.5f - flow * 4f, -10.5f, -8.8f, -7.5f);
            hat.CloseFigure();
            using (var hbr = new LinearGradientBrush(new PointF(6, -16), new PointF(tipX, tipY), C(0xf02b3e), C(0x9e1020)))
                g.FillPath(hbr, hat);
            using (var pen = Stroke(Ink, 1.6f))
                g.DrawPath(pen, hat);
        }
        // Hat white fur brim
        Box(g, Ink, -10.8f, -11.2f, 21.6f, 6.2f, 3.1f);
        Box(g, C(0xfffaf2), -9.6f, -10.1f, 19.2f, 4.2f, 2.1f);
        // Bouncing fluffy white pom-pom at hat tip
        Oval(g, Ink, tipX - 4.4f, tipY - 4.2f, 8.8f, 8.8f);
        Oval(g, C(0xfffdf8), tipX - 3.3f, tipY - 3.1f, 6.6f, 6.6f);

        g.Restore(hd);

        // --- Santa's Action Arm (holding reins / tossing gift / shaking golden bell / nibbling gingerbread) ---
        if (p.Heat > 0.05f) {
            // Charging! Santa raises and vigorously shakes a gleaming golden bell!
            float ring = Art.Sin(t * 42) * 26f;
            var ba = g.Save();
            g.TranslateTransform(6, -5);
            g.RotateTransform(-38 + ring * 0.45f);
            Line(g, Ink, 7.2f, 0, 0, 12, -4);
            Line(g, C(0xe02638), 4.6f, 0, 0, 12, -4);
            Oval(g, Ink, 9.5f, -7.2f, 6.2f, 6.2f);
            Oval(g, C(0x2a4f2e), 10.4f, -6.3f, 4.4f, 4.4f);
            // Gleaming Golden Christmas Bell
            g.TranslateTransform(14, -7);
            g.RotateTransform(ring);
            if (bellGlow != null) {
                float br = 12f + p.Heat * 12f;
                g.DrawImage(bellGlow, -br, -br, br * 2, br * 2);
            }
            Poly(g, C(0xffe169), Ink, 1.5f, 0, -5, 5.5f, 3.5f, -5.5f, 3.5f);
            Oval(g, C(0xc97b14), -2f, 2.2f, 4f, 3.2f);
            // Sound wave arcs around ringing bell
            int ra = (int)(180 * (0.4f + 0.6f * p.Heat));
            Curve(g, C(0xfff1a1, ra), 1.6f, 7, -4, 10, -1, 10, 2, 7, 5);
            Curve(g, C(0xfff1a1, ra), 1.6f, -7, -4, -10, -1, -10, 2, -7, 5);
            g.Restore(ba);
        } else if (eating) {
            // Idle Mode 1: Santa pulls out a cute gingerbread man cookie and takes happy nibbles!
            float chomp = Art.Sin(p.IdleTime * 7.5f);
            float armLift = Math.Max(0, chomp) * 3.5f;
            Line(g, Ink, 6.8f, 5, -3, 13, -7 - armLift);
            Line(g, C(0xe02638), 4.4f, 5, -3, 13, -7 - armLift);
            Oval(g, C(0x2d5432), 11, -9.5f - armLift, 4.8f, 4.8f);
            // Tiny gingerbread man cookie
            var gb2 = g.Save();
            g.TranslateTransform(16, -12.5f - armLift);
            g.RotateTransform(-12 + chomp * 8f);
            Oval(g, Ink, -3.8f, -6.2f, 7.6f, 7.6f);
            Oval(g, C(0xc87d3e), -2.8f, -5.2f, 5.6f, 5.6f);
            Box(g, Ink, -3.4f, 0.5f, 6.8f, 6.5f, 2.5f);
            Box(g, C(0xc87d3e), -2.4f, 1.2f, 4.8f, 5.1f, 2f);
            Line(g, C(0xc87d3e), 2.5f, -5, 2.5f, 5, 2.5f);
            Oval(g, C(0xffffff), -1.4f, -3.5f, 1.2f, 1.2f);
            Oval(g, C(0xffffff), 0.6f, -3.5f, 1.2f, 1.2f);
            Oval(g, C(0xe6293a), -0.8f, 2.5f, 1.6f, 1.6f);
            // Tiny cookie crumbs flying when chomping!
            if (chomp > 0.35f) {
                Oval(g, C(0xe2a062, 200), -5 - chomp * 3, -4 + chomp * 4, 1.8f, 1.8f);
                Oval(g, C(0xe2a062, 180), -3 - chomp * 2, -1 + chomp * 6, 1.5f, 1.5f);
            }
            g.Restore(gb2);
        } else {
            // Normal driving / gift-tossing arm
            float ax = 15 + p.Toss * 9f;
            float ay = -1 - p.Toss * 11f;
            Line(g, Ink, 7.2f, 5, -4, ax, ay);
            Line(g, C(0xe02638), 4.6f, 5, -4, ax, ay);
            Oval(g, Ink, ax - 3.2f, ay - 3.2f, 6.4f, 6.4f);
            Oval(g, C(0x2a5430), ax - 2.3f, ay - 2.3f, 4.6f, 4.6f);
        }

        g.Restore(sc);

        // --- C. Sleigh Body (drawn in front of Santa's lower body!) ---
        using (var body = new GraphicsPath()) {
            body.AddBezier(-34, -8, -32, 8, -22, 11, 16, 10);
            body.AddBezier(16, 10, 26, 9, 30, 1, 25, -5);
            body.AddBezier(25, -5, 19, -2, 15, 2, 10, 1);
            body.AddBezier(10, 1, 2, -2, -14, -2, -26, -12);
            body.AddBezier(-26, -12, -31, -14, -35, -12, -34, -8);
            body.CloseFigure();
            using (var sbr = new LinearGradientBrush(new PointF(-20, -10), new PointF(20, 11), C(0xe02436), C(0x8c0e1b)))
                g.FillPath(sbr, body);
            using (var pen = Stroke(Ink, 1.8f))
                g.DrawPath(pen, body);
        }
        // Golden top trim along sleigh edge
        Curve(g, C(0xffde6e), 2.3f, -31, -11, -18, -2, 6, 2, 24, -4);
        // Cute holly accent on sleigh side
        Oval(g, C(0x2ea653), -8, 1.5f, 7, 3.8f);
        Oval(g, C(0x2ea653), -1, 1.5f, 7, 3.8f);
        Oval(g, C(0xffd75e), -2.5f, 2.2f, 3.2f, 3.2f);

        // --- D. Golden Curled Sleigh Runners ---
        // Struts
        Line(g, C(0xd99d2b), 2.3f, -20, 9, -20, 15.5f);
        Line(g, C(0xd99d2b), 2.3f, 11, 9, 13, 15.5f);
        // Runner rail with iconic front scroll curl
        Curve(g, Ink, 5.2f, -33, 15.5f, -5, 16.5f, 22, 16.5f, 31, 11.5f);
        Curve(g, Ink, 4.6f, 31, 11.5f, 35, 8.5f, 34, 2.5f, 29, 3.5f);
        Curve(g, C(0xf7c954), 2.8f, -33, 15.5f, -5, 16.5f, 22, 16.5f, 31, 11.5f);
        Curve(g, C(0xffe58c), 2.4f, 31, 11.5f, 35, 8.5f, 34, 2.5f, 29, 3.5f);

        g.Restore(ss);
    }

    static void DrawSnoozeZzz(Graphics g, float idleTime) {
        string[] zs = { "z", "Z", "Z" };
        for (int i = 0; i < 3; i++) {
            float k = (idleTime * 0.55f + i * 0.33f) % 1f;
            float x = -14 + i * 5 + Art.Sin(k * 5 + i) * 3.5f;
            float y = -38 - k * 28f;
            int alpha = (int)(225 * Art.Sin(k * Math.PI));
            float sz = 9f + k * 6f;
            using (var f = new Font("Segoe UI", sz, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var sh = new SolidBrush(C(0x16122a, alpha)))
            using (var br = new SolidBrush(C(0xdbf0ff, alpha))) {
                g.DrawString(zs[i], f, sh, x + 1, y + 1);
                g.DrawString(zs[i], f, br, x, y);
            }
        }
    }
}
}
