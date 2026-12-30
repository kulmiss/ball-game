using System;
using System.Collections.Generic;
using System.Numerics;

namespace BallGame.Core
{
    /// <summary>
    /// Builds any of the 100 levels from reusable track pieces. The same number always gives the same level.
    /// </summary>
    public sealed partial class LevelBuilder
    {
        public const int LevelCount = 100, PerWorld = 20;
        const float Flat = -2.2f * M.Deg, Curb = 0.3f;
        /// <summary>Which level of each world hides the lantern piece.</summary>
        public static readonly int[] LanternIndex = { 7, 11, 13, 15, 17 };
        /// <summary>First level in which each obstacle can appear, in ObstacleKind order.</summary>
        public static readonly int[] FirstLevel = { 3, 5, 8, 21, 24, 27, 41, 44, 47, 61, 64, 67, 81, 84, 87, 4, 5, 11, 13, 16, 1, 7, 6 };
        /// <summary>Different layouts for levels where the first layout did not work well.</summary>
        static readonly Dictionary<int, uint> Reseed = LevelTuning.Seeds;

        LevelData lv; Rng r; Ribbon cur;
        Vector3 pos; float yaw, pitch, bank, width; float D;
        float railChance; float coinSide = 1;
        readonly List<List<Coin>> coinGroups = new List<List<Coin>>();

        public static LevelData Build(int number) => new LevelBuilder().Make(number, 0, 0, false);
        public static LevelData Build(int number, uint seed, float extra = 0) => new LevelBuilder().Make(number, seed, extra, true);

        public static int WorldOf(int n) => (n - 1) / PerWorld;
        public static int IndexOf(int n) => (n - 1) % PerWorld + 1;
        public static LevelKind KindOf(int n) { int i = IndexOf(n); return i == 20 ? LevelKind.Boss : i == 9 || i == 19 ? LevelKind.Bonus : LevelKind.Normal; }
        /// <summary>0 is the easiest level and 1 the hardest. Each new world starts a little easier than the last one ended.</summary>
        public static float Difficulty(int n) => M.Clamp01(WorldOf(n) * 0.16f + (IndexOf(n) - 1) / 19f * 0.30f + (WorldOf(n) == 0 ? 0 : 0.04f));

        int S => lv.Guide.Count - 1;

        LevelData Make(int n, uint seed, float extra, bool forced)
        {
            if (!forced) { Reseed.TryGetValue(n, out seed); LevelTuning.Extra.TryGetValue(n, out extra); }
            lv = new LevelData { Number = n, World = WorldOf(n), IndexInWorld = IndexOf(n), Kind = KindOf(n) };
            if (lv.Kind == LevelKind.Boss) lv.Boss = (BossKind)(lv.World + 1);
            r = new Rng((uint)n * 7919u + seed * 104729u + 17u);
            D = M.Clamp01(Difficulty(n) + extra);
            width = M.Lerp(3.4f, 2.5f, D);
            railChance = n <= 3 ? 1f : M.Lerp(0.9f, 0.3f, D);
            pitch = Flat;
            lv.Guide.Add(Now());
            Go(16, 0, Flat, width, true);
            Checkpoint(5);
            if (n <= WorldOne.Length) WorldOneBody(); else if (lv.Kind == LevelKind.Bonus) BonusBody(); else if (lv.Kind == LevelKind.Boss) BossBody(); else NormalBody();
            Finish(); if (lv.Kind != LevelKind.Bonus) MoreCheckpoints();
            PlaceCoins(); UsefulPowers(); if (lv.Goal == Goal.Coins) lv.Need = (int)(lv.Coins.Count * .6f);
            return lv;
        }

        // ---------- turtle ----------
        Frame Now()
        {
            Frame f; float cy = M.Cos(yaw), sy = M.Sin(yaw), cp = M.Cos(pitch), sp = M.Sin(pitch);
            f.F = new Vector3(sy * cp, sp, cy * cp); f.R = new Vector3(cy, 0, -sy); f.U = Vector3.Cross(f.F, f.R);
            if (bank != 0) { var q = M.AxisAngle(f.F, bank); f.R = M.Rot(q, f.R); f.U = M.Rot(q, f.U); }
            f.P = pos; f.W = width; return f;
        }
        void Solid(float railL, float railR, int style = 0)
        {
            if (cur == null) { cur = new Ribbon { Style = style }; lv.Ribbons.Add(cur); }
            cur.Add(lv.Guide[S], S, railL, railR);
        }
        void Cut() => cur = null;

        /// <summary>Moves forward, building track if solid is true.</summary>
        void Go(int len, float turn, float pitchTo, float widthTo, bool solid, float railL = Curb, float railR = Curb, int style = 0)
        {
            float y0 = yaw, p0 = pitch, w0 = width;
            if (solid && (cur == null || cur.Style != style)) { cur = null; Solid(railL, railR, style); }
            if (!solid) Cut();
            for (int i = 1; i <= len; i++)
            {
                float k = M.Smooth((i - 0.5f) / len);
                yaw = y0 + turn * k; pitch = M.Lerp(p0, pitchTo, k);
                bank = -turn / len * 2.2f * M.Sin(M.PI * i / len);     // lean gently into bends
                pos += Now().F;
                k = M.Smooth(i / (float)len);
                yaw = y0 + turn * k; pitch = M.Lerp(p0, pitchTo, k); width = M.Lerp(w0, widthTo, k);
                if (i == len) bank = 0;
                lv.Guide.Add(Now());
                if (solid) Solid(railL, railR, style);
            }
        }
        /// <summary>A gap that lands drop metres lower.</summary>
        void Hop(int gap, float drop)
        {
            Cut(); pitch = Flat;
            var f = Now().F; f.Y = 0; f = M.Norm(f); var start = pos;
            for (int i = 1; i <= gap; i++)
            {
                float k = i / (float)gap; pos = start + f * i - Vector3.UnitY * drop * k * k;
                lv.Guide.Add(Now());
            }
        }
        void Rails(out float a, out float b) { a = r.Chance(railChance) ? Curb : 0; b = r.Chance(railChance) ? Curb : 0; }
        void Checkpoint(int back = 3) => lv.Checkpoints.Add(new Checkpoint { S = Math.Max(3, S - back) });
        /// <summary>Where the way between two checkpoints is long, one more goes to a calm place near its middle, so that a fall never costs too much.</summary>
        void MoreCheckpoints()
        {
            const float Long = 105, Room = 40; var l = lv.Checkpoints;
            for (int i = 0; i < l.Count; i++)
            {
                float a = l[i].S, b = i + 1 < l.Count ? l[i + 1].S : lv.FinishS, best = -1; if (b - a < Long) continue;
                for (float s = (float)Math.Ceiling(a + Room); s <= b - Room; s++) if ((best < 0 || M.Abs(s - (a + b) / 2) < M.Abs(best - (a + b) / 2)) && IsCalm(s)) best = s;
                if (best > 0) { l.Insert(i + 1, new Checkpoint { S = best }); i--; }
            }
        }
        /// <summary>True for a wide piece of plain track with nothing dangerous around it.</summary>
        bool IsCalm(float s)
        {
            foreach (var z in lv.Zones) if (s > z.A - 14 && s < z.B + 3) return false; foreach (var k in lv.Forks) if (s > k.S0 - 14 && s < k.S0 + 40) return false;
            foreach (var o in lv.Obstacles) { float d = o.S - s, back = 7, front = 13; if (o.Kind == ObstacleKind.Log || o.Kind == ObstacleKind.Boda) { back = o.Reach; front = o.Reach + 4; } if (o.Kind != ObstacleKind.Dash && d > -back && d < front) return false; }
            Ribbon on = null; foreach (var b in lv.Ribbons) if (b.Style == 0 && s - 5 >= b.S0 && s + 13 <= b.S1) on = b; if (on == null) return false;
            for (int i = -2; i <= 8; i++) { var f = lv.At(s + i); if (f.W < 2.2f || f.F.Y > .12f || f.F.Y < -.2f) return false; } return true;
        }
        float Turn(float max)
        {
            float t = r.Range(0.5f, 1f) * max * r.Sign();
            if (M.Abs(yaw + t) > 55 * M.Deg) t = -t;       // keep heading roughly forward so the track never crosses itself
            return t;
        }

        // ---------- coins ----------
        void CoinRow(float s0, float s1, float x0, float x1, int n, float arc = 0, float offset = 0)
        {
            var g = new List<Coin>();
            for (int i = 0; i < n; i++)
            {
                float k = n == 1 ? 0.5f : i / (float)(n - 1), s = M.Lerp(s0, s1, k); var f = lv.At(s);
                g.Add(new Coin { P = f.At(M.Lerp(x0, x1, k) + offset, 0.75f + arc * 4 * k * (1 - k)), S = s });
            }
            coinGroups.Add(g);
        }
        void Coins(int s0, int s1)
        {
            float w = lv.At(s0).W - 0.9f; coinSide = -coinSide;
            int n = Math.Max(3, Math.Min(6, (s1 - s0) / 2));
            if (r.Chance(0.5f)) CoinRow(s0, s1, coinSide * w * 0.8f, coinSide * w * 0.8f, n);
            else CoinRow(s0, s1, -coinSide * w * 0.7f, coinSide * w * 0.7f, n);
        }
        void PlaceCoins()
        {
            int want = lv.Goal == Goal.Coins ? 40 : lv.Kind == LevelKind.Bonus ? 75 : lv.Kind == LevelKind.Boss ? 40 : 22 + (int)(3.5f * lv.World);
            int have = 0; foreach (var g in coinGroups) have += g.Count;
            float keep = Math.Min(1f, want / (float)Math.Max(1, have)), acc = 0.5f;
            foreach (var g in coinGroups)
            {
                acc += keep;
                if (acc >= 1f) { acc -= 1f; lv.Coins.AddRange(g); }
            }
        }
        /// <summary>Coins that a magnet can still reach before it runs out.</summary>
        public static int CoinsAfter(LevelData lv, float s) { int n = 0; foreach (var c in lv.Coins) if (c.S > s + 2 && c.S < s + 95) n++; return n; }
        /// <summary>True if something dangerous still comes after this place.</summary>
        public static bool DangerAfter(LevelData lv, float s) { foreach (var o in lv.Obstacles) if (o.S > s + 4 && o.Kind != ObstacleKind.Pots && o.Kind != ObstacleKind.Dash && o.Kind != ObstacleKind.Spring) return true; return false; }
        /// <summary>A magnet needs coins ahead and a shield needs danger ahead. A magnet without coins becomes a shield, and what helps nobody goes away.</summary>
        void UsefulPowers()
        {
            for (int i = lv.Powers.Count - 1; i >= 0; i--)
            {
                var p = lv.Powers[i]; if (p.Kind == PowerKind.Boost || (p.Kind == PowerKind.Magnet && CoinsAfter(lv, p.S) >= 6)) continue;
                if (DangerAfter(lv, p.S)) { p.Kind = PowerKind.Shield; lv.Powers[i] = p; } else lv.Powers.RemoveAt(i);
            }
        }
        void Power(float s, float x)
        {
            int kinds = lv.Number >= 22 ? 3 : lv.Number >= 12 ? 2 : lv.Number >= 6 ? 1 : 0;
            if (kinds == 0) return;
            var k = (PowerKind)r.Range(0, kinds);
            // Show a new power-up in the level that introduces it.
            if (lv.Powers.Count == 0) { if (lv.Number == 12) k = PowerKind.Shield; if (lv.Number == 22) k = PowerKind.Boost; }
            lv.Powers.Add(new PowerUp { P = lv.At(s).At(x, 0.9f), S = s, Kind = k });
        }

        /// <summary>No speed boost right before a place that asks for care. Level 22 shows the boost for the first time and keeps it.</summary>
        void Calm()
        {
            int i = lv.Powers.Count - 1; if (i < 0 || lv.Number == 22) return; var p = lv.Powers[i]; if (p.Kind != PowerKind.Boost || S - p.S > 40) return; p.Kind = PowerKind.Magnet; lv.Powers[i] = p;
        }

        // ---------- pieces ----------
        void Rest(int len) { Rails(out var a, out var b); int s = S; Go(len, 0, Flat, width, true, a, b); if (len >= 8) Coins(s + 2, S - 1); }

        void Bend()
        {
            lv.Sections.Add("Bend"); Rails(out var a, out var b); int s = S; int len = r.Range(18, 28);
            Go(len, Turn(M.Lerp(38, 62, D) * M.Deg), Flat, width, true, a, b); Coins(s + 5, S - 5);
        }
        void SBend()
        {
            lv.Sections.Add("SBend"); Rails(out var a, out var b); float t = Turn(M.Lerp(30, 50, D) * M.Deg); int s = S;
            Go(16, t, Flat, width, true, a, b); Go(20, -1.6f * t, Flat, width, true, a, b); Coins(s + 14, S - 8); Go(12, 0.6f * t, Flat, width, true, a, b);
        }
        void Hill()
        {
            lv.Sections.Add("Hill"); Rails(out var a, out var b); int s = S; float up = M.Lerp(6, 9, D) * M.Deg;
            Go(9, 0, up, width, true, a, b); Go(12, 0, -up * 1.5f, width, true, a, b); Go(10, 0, Flat, width, true, a, b); Coins(s + 12, S - 6);
        }
        void Drop()
        {
            lv.Sections.Add("Drop"); Rails(out var a, out var b); int s = S;
            Go(10, 0, -15 * M.Deg, width, true, a, b); Go(8, 0, -15 * M.Deg, width, true, a, b); Go(12, 0, Flat, width, true, a, b); Coins(s + 6, S - 8);
        }
        void Ramp()
        {
            lv.Sections.Add("Ramp"); int s = S;
            Go(12, 0, -5 * M.Deg, width, true); Go(6, 0, 13 * M.Deg, width, true, Curb, Curb, 1);
            int gap = 3 + (int)(D * 2.4f + r.Value()); int s1 = S;
            int land = S + gap; Hop(gap, M.Lerp(1.4f, 1.0f, D));
            width = Math.Min(width + 0.4f, 3.6f); float w = width; Go(16, 0, Flat, w - 0.4f, true);
            CoinRow(s1 - 1, land + 3, 0, 0, 5, 0.9f, 0);   // only now, because the row ends on the piece after the gap
        }
        void Narrow()
        {
            lv.Sections.Add("Narrow"); Calm(); float w = width, n = M.Lerp(1.7f, 1.05f, D); int s = S;
            Go(6, 0, Flat, n, true, 0, 0); Go(r.Range(12, 20), Turn(M.Lerp(5, 28, D) * M.Deg), Flat, n, true, 0, 0);
            CoinRow(s + 6, S - 1, 0, 0, 5); Go(6, 0, Flat, w, true, 0, 0);
        }
        /// <summary>Two paths: one wide and safe, one narrow with more coins.</summary>
        void Split()
        {
            lv.Sections.Add("Split"); Calm(); float w = width; int s0 = S; const int len = 36; const float sep = 4.6f;
            Go(4, 0, Flat, w, true); s0 = S; float side = r.Sign(); Go(len, Turn(20 * M.Deg), Flat, w, false);
            var a = new Ribbon(); var b = new Ribbon(); float nw = M.Lerp(1.5f, 1.15f, D);
            var fork = new Fork { S0 = s0 }; lv.Forks.Add(fork);
            for (int i = s0; i <= S; i++)
            {
                float k = (i - s0) / (float)len, o = M.Smooth(Math.Min(k, 1 - k) * 2.6f);
                var f = lv.Guide[i]; float wa = M.Lerp(w * 0.5f, w * 0.72f, o), wb = M.Lerp(w * 0.5f, nw, o);
                var fa = f; fa.P = f.At(side * M.Lerp(w * 0.5f, sep, o), 0); fa.W = wa; a.Add(fa, i, Curb * o, Curb * o);
                var fb = f; fb.P = f.At(-side * M.Lerp(w * 0.5f, sep, o), 0); fb.W = wb; b.Add(fb, i, 0, 0);
                if (k > .45f) continue; float ea = M.Lerp(w * 0.5f, sep, o) - wa, eb = M.Lerp(w * 0.5f, sep, o) - wb; fork.R.Add(side > 0 ? ea : eb); fork.L.Add(side > 0 ? -eb : -ea);
            }
            lv.Ribbons.Add(a); lv.Ribbons.Add(b);
            CoinRow(s0 + 12, S - 12, -side * sep, -side * sep, 6); CoinRow(s0 + 14, S - 14, side * sep, side * sep, 3);
            Power(s0 + len * 0.5f, -side * sep);
            Go(8, 0, Flat, w, true);
        }

        /// <summary>A thin, unprotected side path with the lantern piece in the middle.</summary>
        void HiddenPath()
        {
            lv.Sections.Add("Lantern"); Go(4, 0, Flat, width, true); int s0 = S; const int len = 40; float w = width, side = r.Sign();
            Go(len, 0, Flat, w, true, side < 0 ? 0 : Curb, side > 0 ? 0 : Curb);
            var a = new Ribbon { Style = 3 }; const float hw = 0.95f;
            for (int i = s0 + 2; i <= S - 2; i++)
            {
                float k = (i - s0 - 2) / (float)(len - 4), o = M.Smooth(Math.Min(k, 1 - k) * 3f); var f = lv.Guide[i];
                f.P = f.At(side * M.Lerp(w - hw, w + 3.6f, o), M.Lerp(-0.02f, 1.1f, o)); f.W = hw; a.Add(f, i, 0, 0);
            }
            lv.Ribbons.Add(a);
            lv.LanternS = s0 + len * 0.5f; lv.Lantern = lv.At(lv.LanternS).At(side * (w + 3.6f), 1.1f + 0.95f);
            Coins(s0 + 14, S - 14);
        }

        // ---------- obstacles ----------
        float Slow => M.Lerp(1.3f, 0.85f, D);
        void Put(Obstacle o, float period) { o.Period = period * Slow; o.Phase = r.Value(); o.Side = r.Sign(); lv.Obstacles.Add(o); }

        void Hazard(ObstacleKind k, int count, bool easy)
        {
            lv.Sections.Add(k.ToString()); Rails(out var ra, out var rb); if (easy) ra = rb = Curb; if (k == ObstacleKind.Platform || k == ObstacleKind.Matatus || k == ObstacleKind.Tiles || k == ObstacleKind.Bridge) Calm();
            int s; float w = width;
            switch (k)
            {
                case ObstacleKind.Log: s = S; Go(44, Turn(1 * M.Deg), Flat, w, true, Curb, Curb); Put(new Logs(s + 22, lv, count), 6.2f); Coins(s + 8, s + 18); Coins(s + 24, s + 36); break;
                case ObstacleKind.Platform:
                {
                    int gap = easy ? 9 : 9 + (int)(D * 3); Go(10, 0, 0, w, true); s = S; var a = lv.Guide[S]; Go(gap, 0, 0, w, false); var b = lv.Guide[S];
                    var o = new MovingPlatform(s + gap * 0.5f, a, b, gap); Put(o, 5.6f); CoinRow(s + 2, S - 2, 0, 0, 3); Go(12, 0, Flat, w, true); break;
                }
                case ObstacleKind.Tiles:
                {
                    Go(8, 0, 0, w, true); s = S; int rows = easy ? 4 : 5 + (int)(D * 3); const float len = 2f;
                    Go((int)(rows * len), 0, 0, w, false);
                    var o = new BreakingTiles(s + rows * len * 0.5f, lv, s, rows, 3, len); lv.Obstacles.Add(o);
                    CoinRow(s + 1, S - 1, 0, 0, 4); Go(10, 0, Flat, w, true); break;
                }
                case ObstacleKind.Bridge:
                {
                    Go(8, 0, 0, w, true); s = S; int len = easy ? 10 : 12 + (int)(D * 5); float bw = easy ? w : w * 0.85f;
                    Go(len, 0, 0, w, false); var f = lv.At(s + len * 0.5f); f.W = bw;
                    var o = new TiltBridge(s + len * 0.5f, f, len) { MaxTilt = (easy ? 14 : M.Lerp(15, 21, D)) * M.Deg }; lv.Obstacles.Add(o);
                    CoinRow(s + 2, S - 2, 0, 0, 5); Go(12, 0, Flat, w, true); break;
                }
                case ObstacleKind.Boda:
                    s = S; Go(38, Turn(14 * M.Deg), Flat, w, true, Curb, Curb); Put(new Boda(s + 19, lv, easy ? 1 : 2), 5.5f); Coins(s + 6, s + 16); Coins(s + 20, s + 32); break;
                default:
                {
                    int step = k == ObstacleKind.Matatus ? 14 : k == ObstacleKind.Drum ? 6 : 9;
                    s = S; Go(8 + step * count, Turn(r.Chance(0.4f) ? 16 * M.Deg : 1 * M.Deg), Flat, w, true, ra, rb);
                    float ph = r.Value(), sd = r.Sign();
                    for (int i = 0; i < count; i++)
                    {
                        float at = s + 7 + step * i; var f = lv.At(at); Obstacle o; float per = 3f;
                        switch (k)
                        {
                            case ObstacleKind.Hammer: o = new Hammer(at, f); per = 2.7f; break;
                            case ObstacleKind.SpinBar: o = new SpinBar(at, f); per = 3.6f; break;
                            case ObstacleKind.Zebra: o = new ZebraCrossing(at, f, easy ? 1 : D < 0.5f ? 2 : 3); per = 5f; break;
                            case ObstacleKind.BoatBoom: o = new BoatBoom(at, f); per = 3.8f; break;
                            case ObstacleKind.Coconuts: o = new Coconuts(at, f, ref r, easy ? 2 : 3); per = 3.2f; break;
                            case ObstacleKind.Pusher: o = new Pusher(at, f); per = 2.8f; break;
                            case ObstacleKind.Handcart: o = new HandcartCrossing(at, f, easy ? 1 : 2); per = 5f; break;
                            case ObstacleKind.Drum: o = new Drum(at, f, sd * (i % 2 == 0 ? 1 : -1) * w * 0.38f); break;
                            case ObstacleKind.Matatus: o = new MatatuCrossing(at, f); per = 7.5f; break;
                            case ObstacleKind.Geyser: o = new Geyser(at, f, easy ? 2 : 3); per = 3.4f; break;
                            case ObstacleKind.Gate: o = new ShieldGate(at, f); per = 4.2f; break;
                            case ObstacleKind.Snowball: o = new WreckingSnowball(at, f); per = 3.8f; break;
                            default: o = new Lobelia(at, f); per = 3.6f; break;
                        }
                        Put(o, per); o.Phase = M.Frac(ph + i * 0.29f); o.Side = i % 2 == 0 ? sd : -sd;
                    }
                    if (k != ObstacleKind.Matatus) Coins(s + 9, S - 3); else Coins(S - 7, S - 1);
                    Go(6, 0, Flat, w, true, ra, rb); break;
                }
            }
        }
        List<ObstacleKind> Known(bool forChase)
        {
            var l = new List<ObstacleKind>();
            for (int i = 0; i < 15; i++)
            {
                var k = (ObstacleKind)i;
                if (FirstLevel[i] > lv.Number) continue;
                if (forChase && (k == ObstacleKind.Platform || k == ObstacleKind.Matatus || k == ObstacleKind.Boda || k == ObstacleKind.SpinBar || k == ObstacleKind.Snowball || k == ObstacleKind.Handcart)) continue;
                l.Add(k); if (i / 3 == lv.World) { l.Add(k); l.Add(k); }     // favour this world's own obstacles
            }
            return l;
        }
        void Shape(int pick)
        {
            switch (pick)
            {
                case 0: Bend(); break;
                case 1: SBend(); break;
                case 2: Hill(); break;
                case 3: Drop(); break;
                case 4: Ramp(); break;
                case 5: Narrow(); break;
                default: Split(); break;
            }
        }
        int NextShape(ref int last)
        {
            int n = lv.Number, max = n == 1 ? 2 : n == 2 ? 4 : n < 4 ? 5 : n < 7 ? 6 : 7, p;
            do p = r.Range(0, max); while (p == last);
            last = p; return p;
        }

        // ---------- level kinds ----------
        void NormalBody()
        {
            int n = lv.Number; float target = M.Lerp(215, 400, M.Sqrt(M.Clamp01(D / 0.98f))) * (n == 1 ? 0.75f : 1f);
            var known = Known(false); int last = -1, lastHaz = -1, fresh = -1, made = 0; bool hidden = false;
            for (int i = 0; i < 15; i++) if (FirstLevel[i] == n) fresh = i;
            if (n == 2) { Hill(); Coins(S - 6, S); }
            if (n == 4) Ramp();
            while (S < target)
            {
                Shape(NextShape(ref last));
                if (lv.IndexInWorld == LanternIndex[lv.World] && !hidden && S > target * 0.4f) { HiddenPath(); hidden = true; }
                if (S > 60 && lv.Checkpoints[lv.Checkpoints.Count - 1].S < S - 60) { Rest(10); Checkpoint(6); }
                if (known.Count == 0) continue;
                ObstacleKind k;
                if (fresh >= 0 && made < 2) k = (ObstacleKind)fresh;       // teach the new obstacle first, on its own
                else { int tries = 0; do k = known[r.Range(0, known.Count)]; while ((int)k == lastHaz && tries++ < 4); }
                bool easy = fresh >= 0 && made < 2 && (int)k == fresh;
                Hazard(k, easy ? 1 : 1 + (int)(D * 1.7f + r.Value() * 0.8f), easy); lastHaz = (int)k; made++;
                if (made % 2 == 1) Power(S - 2, r.Range(-0.5f, 0.5f) * width);
                Rest(8);
            }
            if (lv.IndexInWorld == LanternIndex[lv.World] && !hidden) HiddenPath();
        }

        void BonusBody()
        {
            lv.TimeLimit = 25; width = 4f; railChance = 1; float save = D; D = 0.1f; int last = -1;
            Go(6, 0, Flat, width, true);
            while (S < 310)
            {
                int p; do p = r.Range(0, 5); while (p == last); last = p; Shape(p);
                int s = S; Go(20, 0, Flat, width, true);
                CoinRow(s + 1, S - 1, -2.6f, -2.6f, 8); CoinRow(s + 1, S - 1, 2.6f, 2.6f, 8);
                CoinRow(s + 1, S - 1, r.Sign() * 1.6f, r.Sign() * -1.6f, 8);
                if (lv.Powers.Count == 0 && lv.Number >= 6) lv.Powers.Add(new PowerUp { P = lv.At(s + 2).At(0, 0.9f), S = s + 2, Kind = PowerKind.Magnet });
            }
            D = save;
        }

        void BossBody()
        {
            bool chase = lv.Boss == BossKind.Rhino || lv.Boss == BossKind.Matatu || lv.Boss == BossKind.Snowball;
            float target = chase ? 410 : 340; int last = -1; float save = D;
            if (chase)
            {
                D *= 0.75f; width += 0.35f; railChance = 1; Go(14, 0, Flat, width, true);
                var known = Known(true);
                while (S < target)
                {
                    int p; do p = r.Range(0, 5); while (p == last); last = p; Shape(p);
                    Hazard(known[r.Range(0, known.Count)], 1, true); Rest(8);
                    if (lv.Checkpoints[lv.Checkpoints.Count - 1].S < S - 80) Checkpoint(4);
                }
            }
            else
            {
                var set = lv.Boss == BossKind.Harbour
                    ? new[] { ObstacleKind.BoatBoom, ObstacleKind.Platform, ObstacleKind.Coconuts, ObstacleKind.Hammer, ObstacleKind.Platform, ObstacleKind.BoatBoom, ObstacleKind.Coconuts }
                    : new[] { ObstacleKind.Handcart, ObstacleKind.Pusher, ObstacleKind.Handcart, ObstacleKind.Drum, ObstacleKind.Handcart, ObstacleKind.Pusher, ObstacleKind.Handcart };
                int i = 0; width += 0.2f;
                while (S < target)
                {
                    Hazard(set[i % set.Length], i % 3 == 2 ? 3 : 2, false); i++;
                    if (lv.Checkpoints[lv.Checkpoints.Count - 1].S < S - 60) { Rest(10); Checkpoint(6); } else Rest(8);
                    if (i % 2 == 0) Shape(r.Range(0, 4));
                }
            }
            Power(S - 3, 0); D = save;
        }

        /// <summary>The finish line, the bonus jump and its x1 to x5 landing pads.</summary>
        void Finish()
        {
            Go(14, 0, Flat, 3.2f, true); lv.FinishS = S; Cut();
            Go(8, 0, -14 * M.Deg, 3.2f, true, Curb, Curb, 2); Go(12, 0, -14 * M.Deg, 3.2f, true, Curb, Curb, 2);
            Go(10, 0, 18 * M.Deg, 3.2f, true, Curb, Curb, 2);
            Cut(); pitch = 0; var f = Now(); f.F.Y = 0; f.F = M.Norm(f.F); f.U = Vector3.UnitY; f.W = 5f; var lip = pos;
            for (int i = 1; i <= 72; i++) { pos = lip + f.F * i - Vector3.UnitY * Math.Min(6f, i * 0.9f); lv.Guide.Add(Now()); }
            for (int i = 0; i < 5; i++)
            {
                float a = i == 0 ? 1 : 5.5f + i * 7.75f, b = i == 4 ? 56 : 5.5f + (i + 1) * 7.75f; var g = f; g.P = lip + f.F * ((a + b) * 0.5f) - Vector3.UnitY * 6f;
                lv.Pads.Add(new Pad { F = g, HalfLen = (b - a) * 0.5f, Mult = i + 1 });
            }
        }
    }
}
