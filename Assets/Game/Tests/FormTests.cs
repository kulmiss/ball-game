using System.Collections.Generic;
using System.Numerics;
using BallGame.Core;
using NUnit.Framework;

namespace BallGame.Tests
{
    /// <summary>The magic gates that change the ball, and the fire meter.</summary>
    public class FormTests
    {
        static IEnumerable<(int N, Zone Z)> Zones() { for (int n = 1; n <= 100; n++) foreach (var z in LevelBuilder.Build(n).Zones) yield return (n, z); }
        /// <summary>A ball that already rolls at a place, to the side by x.</summary>
        static Sim Rolling(int n, float s, float x, float v)
        {
            var sim = new Sim(LevelBuilder.Build(n)); sim.Step(new Vector2(0, .01f)); var f = sim.Level.At(s); sim.Ball.S = s; sim.Ball.P = f.At(x, Sim.R); sim.Ball.V = f.F * v; sim.BossOn = false; sim.Events.Clear(); return sim;
        }
        static bool Had(Sim s, Ev e) => s.Events.Exists(x => x.Kind == e);

        [Test] public void EveryFormIsUsedAndItsStretchIsFair()
        {
            var seen = new HashSet<Form>(); foreach (var (n, z) in Zones())
            {
                var lv = LevelBuilder.Build(n); seen.Add(z.Form); string at = $"level {n}, {z.Form} at {z.A}"; Assert.Greater(z.A, 12, at); Assert.Greater(z.B, z.A + 20, at); Assert.Less(z.B, lv.FinishS - 12, at); Assert.AreNotEqual(LevelKind.Boss, lv.Kind, at);
                foreach (var g in new[] { z.A, z.B }) { bool on = false; foreach (var b in lv.Ribbons) if (b.S0 <= g - 3 && b.S1 >= g + 5) on = true; Assert.IsTrue(on, "gate over nothing, " + at); foreach (var o in lv.Obstacles) if (o.Kind != ObstacleKind.Pots && o.Kind != ObstacleKind.Dash) Assert.Greater(M.Abs(o.S - g), 2.5f, $"{o.Kind} in the gate, " + at); }
                foreach (var o in lv.Obstacles) if (o.S > z.A && o.S < z.B) { Assert.AreNotEqual(ObstacleKind.Zebra, o.Kind, "an animal in the way of a changed ball, " + at); if (o.Kind == ObstacleKind.Holes) Assert.AreEqual(Form.Tiny, z.Form, at); if (o.Kind == ObstacleKind.Thorn) Assert.AreEqual(Form.Balloon, z.Form, at); }
                foreach (var c in lv.Checkpoints) Assert.IsFalse(c.S > z.A - 3 && c.S < z.B + 2, "checkpoint between the gates, " + at);
                foreach (var y in lv.Zones) if (y.A != z.A) Assert.IsTrue(y.B < z.A || y.A > z.B, "two forms at once, " + at);
            }
            Assert.AreEqual(3, seen.Count);
        }
        [Test] public void AGiantSmashesEverythingAndNothingHitsIt()
        {
            int all = 0; foreach (var (n, z) in Zones())
            {
                if (z.Form != Form.Giant) continue; foreach (float x in new[] { -2f, 0, 2f })
                {
                    var s = Rolling(n, z.A - 2, x, 12); while (s.Ball.S < z.B - 1 && s.State == SimState.Rolling && s.Time < 25) s.Step(AutoPilot.Steer(s, x, 12)); Assert.AreEqual(SimState.Rolling, s.State, "level " + n); Assert.Greater(s.Ball.S, z.B - 1.1f);
                    Assert.IsFalse(Had(s, Ev.Hit)); foreach (var o in s.Level.Obstacles) if (o.S > z.A && o.S < z.B && o.Kind != ObstacleKind.Pots && o.Kind != ObstacleKind.Dash) { all++; Assert.Greater(o.Broke, 0, $"{o.Kind} still stands, level {n}"); }
                    var parts = new List<Part>(); foreach (var o in s.Level.Obstacles) o.Draw(s.Time, parts); foreach (var p in parts) Assert.IsFalse(float.IsNaN(p.P.X + p.P.Y + p.P.Z + p.Q.W + p.Scale.X));
                    s.Restart(); foreach (var o in s.Level.Obstacles) Assert.AreEqual(0, o.Broke); Assert.AreEqual(Sim.R, s.Size);
                }
            }
            Assert.Greater(all, 9);
        }
        [Test] public void OnlyATinyBallFitsThroughTheHoles()
        {
            int walls = 0; for (int n = 1; n <= 20; n++) foreach (var o in LevelBuilder.Build(n).Obstacles)
            {
                if (!(o is HoleWall w)) continue; foreach (float x in w.X)
                {
                    walls++; var s = Rolling(n, o.S - 4, x, 9); s.Form = Form.Tiny; s.Size = Sim.SizeOf(Form.Tiny); s.Ball.P = s.Level.At(o.S - 4).At(x, s.Size); while (s.Ball.S < o.S + 2 && s.Time < 4) s.Step(AutoPilot.Steer(s, x, 9)); Assert.IsFalse(Had(s, Ev.Hit), "level " + n); Assert.Greater(s.Ball.S, o.S + 1.9f);
                    s = Rolling(n, o.S - 4, x, 9); s.Level.Zones.Clear(); for (int i = 0; i < 240 && s.State == SimState.Rolling; i++) { s.Step(AutoPilot.Steer(s, x, 9)); Assert.Less(s.Ball.S, o.S, "a big ball came through, level " + n); }
                }
            }
            Assert.Greater(walls, 4);
        }
        /// <summary>A player who does nothing in the air must not fall, because letting go feels safe there.</summary>
        [Test] public void ABalloonAlwaysComesDownOnTheTrack()
        {
            int runs = 0; foreach (var (n, z) in Zones())
            {
                if (z.Form != Form.Balloon) continue; foreach (float x in new[] { -2.4f, -1, 0, 1, 2.4f }) foreach (float v in new[] { 3f, 9f, 18f }) foreach (float swipe in new[] { 0, -2f, 2f })
                {
                    var s = Rolling(n, z.A - 1, x, v); float high = 0; while (s.Ball.S < z.B + 5 && s.State == SimState.Rolling && s.Time < 30) { s.Step(new Vector2(s.Form == Form.Balloon && s.Time < 3 ? swipe * Sim.Dt : 0, s.Form == Form.Balloon ? 0 : .002f)); high = System.Math.Max(high, s.Ball.P.Y - s.Level.At(s.Ball.S).P.Y); }
                    runs++; Assert.IsTrue(s.State == SimState.Rolling && s.Ball.S >= z.B + 5, $"level {n}, side {x}, speed {v}, swipe {swipe}: {s.State} at {s.Ball.S}"); Assert.Greater(high, 2.2f); Assert.Less(high, 6);
                }
            }
            Assert.Greater(runs, 100);
        }
        [Test] public void TheBallChangesBackAndForth()
        {
            foreach (var (n, z) in Zones())
            {
                var s = Rolling(n, z.A - 1, 0, 8); for (int i = 0; i < 60 && s.Ball.S < z.A + 3; i++) s.Step(new Vector2(0, .002f)); Assert.AreEqual(z.Form, s.Form); Assert.IsTrue(Had(s, Ev.Form)); Assert.AreNotEqual(Sim.R, s.Size); float was = s.Size;
                var f = s.Level.At(z.B + 1); s.Ball.S = z.B + 1; s.Ball.P = f.At(0, s.Size + .1f); s.Ball.V = f.F * 6; for (int i = 0; i < 80; i++) s.Step(Vector2.Zero); Assert.AreEqual(Form.Normal, s.Form); Assert.AreEqual(Sim.R, s.Size, 1e-3f); Assert.AreEqual(SimState.Rolling, s.State, $"level {n} {z.Form}"); Assert.Less(M.Abs(Vector3.Dot(s.Ball.P - s.Level.At(s.Ball.S).P, s.Level.At(s.Ball.S).U) - Sim.R), .3f, "the ball is inside or above the track");
            }
        }
        [Test] public void TheFireMeterFillsAndCoinsCountDouble()
        {
            var s = new Sim(LevelBuilder.Build(1)); s.Step(new Vector2(0, .01f)); s.Heat = .95f; Assert.AreEqual(0, s.FireT); var pots = s.Level.Obstacles.Find(o => o.Kind == ObstacleKind.Pots); var f = s.Level.At(pots.S - 4); s.Ball.S = pots.S - 4; s.Ball.P = f.At(0, Sim.R); s.Ball.V = f.F * 12;
            for (int i = 0; i < 120 && s.FireT <= 0; i++) s.Step(AutoPilot.Steer(s, 0, 12)); Assert.Greater(s.FireT, 7); Assert.IsTrue(Had(s, Ev.Fire)); int before = s.CoinsTaken; Assert.AreEqual(0, s.FireCoins);
            var c = s.Level.Coins.Find(q => q.S > s.Ball.S + 2); var g = s.Level.At(c.S); s.Ball.S = c.S; s.Ball.P = c.P; s.Ball.V = g.F; s.Step(Vector2.Zero); Assert.Greater(s.CoinsTaken, before); Assert.AreEqual(s.CoinsTaken - before, s.FireCoins);
            for (int i = 0; i < 120 * 9; i++) { s.Ball.V *= .9f; s.Step(Vector2.Zero); } Assert.LessOrEqual(s.FireT, 0); s.Heat = .5f; s.Restart(); Assert.AreEqual((0f, 0f, 0, 0), (s.Heat, s.FireT, s.FireCoins, s.Combo));
            var p = new Progress(new SaveData()); var r = p.Finish(LevelBuilder.Build(3), 10, 3, 1, false, 0, 4); Assert.AreEqual(42, r.Coins);
        }
        [Test] public void ACopyRollsTheSameWayThroughTheGates()
        {
            foreach (var (n, z) in Zones())
            {
                var a = Rolling(n, z.A - 3, .4f, 11); for (int i = 0; i < 150; i++) a.Step(AutoPilot.Steer(a, 0, 11)); var b = new Sim(LevelBuilder.Build(n)); b.CopyFrom(a);
                for (int i = 0; i < 240; i++) { var u = AutoPilot.Steer(a, 0, 11); a.Step(u); b.Step(u); } Assert.Less((a.Ball.P - b.Ball.P).Length(), .05f, $"level {n} {z.Form}"); Assert.AreEqual(a.Size, b.Size, 1e-4f);
            }
        }
    }
}
