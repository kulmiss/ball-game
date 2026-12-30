using System.Collections.Generic;
using System.Numerics;
using BallGame.Core;
using NUnit.Framework;

namespace BallGame.Tests
{
    /// <summary>The goals, the new obstacles and the solid ground of the first twenty levels.</summary>
    public class WorldOneTests
    {
        static Sim New(int n) => new Sim(LevelBuilder.Build(n));
        static void Still(Sim s, float seconds) { for (int i = 0; i < seconds / Sim.Dt; i++) { s.Step(new Vector2(0, i == 0 ? .001f : 0)); if (s.State == SimState.Rolling) s.Ball.V *= .9f; } }
        static bool Had(Sim s, Ev e) => s.Events.Exists(x => x.Kind == e);
        static LevelData First(ObstacleKind k, out Obstacle o) { for (int n = 1; n <= 20; n++) { var lv = LevelBuilder.Build(n); o = lv.Obstacles.Find(x => x.Kind == k); if (o != null) return lv; } o = null; return null; }

        [Test] public void EveryLevelHasItsOwnNameAndWords()
        {
            var names = new HashSet<string>(); var says = new HashSet<string>(); var looks = new HashSet<string>(); LevelData last = null;
            for (int n = 1; n <= 20; n++)
            {
                var lv = LevelBuilder.Build(n); Assert.IsTrue(names.Add(lv.Title), lv.Title); Assert.IsTrue(says.Add(lv.Say), lv.Say); looks.Add(lv.Look + "-" + lv.Place);
                if (last != null) Assert.IsFalse(last.Look == lv.Look && last.Place == lv.Place && last.Goal == lv.Goal, "level " + n + " is like the one before"); last = lv;
            }
            Assert.GreaterOrEqual(looks.Count, 10);
        }
        [Test] public void AllGoalsAreUsed() { foreach (Goal g in System.Enum.GetValues(typeof(Goal))) { bool any = false; for (int n = 1; n <= 20; n++) any |= LevelBuilder.Build(n).Goal == g; Assert.IsTrue(any, g.ToString()); } }
        [Test] public void TheClockRunsOut() { var s = New(5); Assert.AreEqual(Goal.Clock, s.Level.Goal); Still(s, s.Level.TimeLimit + 1); Assert.AreEqual(SimState.TimeUp, s.State); Assert.AreEqual(Lost.Time, s.Why); Assert.AreEqual(0, s.Stars); }
        [Test] public void TheRivalWinsWhenTheBallStops() { var s = New(10); Assert.AreEqual(Goal.Rival, s.Level.Goal); Still(s, 60); Assert.AreEqual(Lost.Rival, s.Why); Assert.AreEqual(SimState.TimeUp, s.State); }
        [Test] public void NobodyIsAskedToGoOnWithoutAChance()
        {
            int seen = 0; for (int n = 1; n <= LevelBuilder.LevelCount; n++)
            {
                var lv = LevelBuilder.Build(n); if (lv.Goal != Goal.Coins) continue; seen++; var s = new Sim(lv); Assert.That(s.CanContinue, "at the start of " + n);
                s.LastCheckpoint = lv.Checkpoints.Count - 1; Assert.That(s.CanContinue, Is.False, "no coins at the last checkpoint of " + n); s.CoinsTaken = lv.Need; Assert.That(s.CanContinue, "enough coins in " + n);
            }
            Assert.That(seen, Is.GreaterThan(0));
        }
        [Test] public void TooFewCoinsDoNotWin()
        {
            var s = New(6); Assert.AreEqual(Goal.Coins, s.Level.Goal); Assert.Less(s.Level.Need, s.Level.Coins.Count);
            s.Ball.S = s.Level.FinishS - 1; s.Ball.P = s.Level.At(s.Ball.S).At(0, Sim.R); for (int i = 0; i < 600 && s.State != SimState.TimeUp && s.State != SimState.Fell; i++) s.Step(new Vector2(0, .05f)); Assert.AreEqual(Lost.Coins, s.Why);
        }
        [Test] public void TheRockCatchesABallThatStops() { var s = New(14); Assert.AreEqual(Goal.Escape, s.Level.Goal); Still(s, 15); Assert.AreEqual(SimState.Fell, s.State); Assert.AreEqual(Lost.Caught, s.Why); }
        [Test] public void AFallenBallRestsOnTheGround()
        {
            foreach (int n in new[] { 1, 3, 4, 6, 13, 25, 45, 65, 85 }) foreach (int side in new[] { -1, 1 })
            {
                var s = New(n); var w = new WorldMesh(s.Level); s.Ground = w.LandAt; s.Water = w.WaterAt; s.PushOut = w.PushOut; float at = s.Level.FinishS * .4f; var f = s.Level.At(at);
                s.Step(new Vector2(0, .01f)); s.Ball.S = at; s.Ball.P = f.At(side * (f.W + 1.2f), 1); s.Ball.V = f.F * 8 + f.R * (side * 3); int still = 0;
                for (int i = 0; i < 120 * 6; i++)
                {
                    s.Step(Vector2.Zero); float land = w.LandAt(s.Ball.P.X, s.Ball.P.Z); Assert.Greater(s.Ball.P.Y, land - .05f, "the ball sinks into the land, level " + n);
                    if (s.State == SimState.Fell && s.Ball.P.Y < System.Math.Max(land, w.WaterAt(s.Ball.P.X, s.Ball.P.Z)) + Sim.R + .3f) still++;
                }
                Assert.AreEqual(SimState.Fell, s.State, "level " + n); Assert.Greater(still, 60, "the ball does not stay on the ground, level " + n);
            }
        }
        [Test] public void AFallIntoTheSeaSplashes()
        {
            var s = New(25); var w = new WorldMesh(s.Level); s.Ground = w.LandAt; s.Water = w.WaterAt; s.PushOut = w.PushOut; bool wet = false;
            for (int k = 2; k < 9; k++) foreach (int side in new[] { -1, 1 }) { s = New(25); s.Ground = w.LandAt; s.Water = w.WaterAt; s.PushOut = w.PushOut; float at = s.Level.FinishS * k * .1f; var f = s.Level.At(at); s.Step(new Vector2(0, .01f)); s.Ball.S = at; s.Ball.P = f.At(side * (f.W + 1.2f), 1); for (int i = 0; i < 480; i++) s.Step(Vector2.Zero); wet |= Had(s, Ev.Splash); }
            Assert.IsTrue(wet);
        }
        [Test] public void PotsNeverStopOrHurtTheBall()
        {
            var lv = First(ObstacleKind.Pots, out var o); var s = new Sim(lv); s.Step(new Vector2(0, .01f)); var f = o.F; s.Ball.S = o.S - 4; s.Ball.P = lv.At(o.S - 4).At(0, Sim.R); s.Ball.V = f.F * 11;
            for (int i = 0; i < 120 && s.Ball.S < o.S + 2; i++) s.Step(AutoPilot.Steer(s, 0, 11)); Assert.IsTrue(Had(s, Ev.Smash), "no pot touched " + s.Ball.S + " of " + o.S + " " + s.State); Assert.IsFalse(Had(s, Ev.Hit)); Assert.Greater(s.Ball.S, o.S + 1.5f); Assert.AreEqual(SimState.Rolling, s.State);
        }
        [Test] public void PotsStayOnTheTrackOrLieOnTheLand()
        {
            int seen = 0, onTrack = 0; for (int n = 1; n <= 20; n++)
            {
                var lv = LevelBuilder.Build(n); var w = new WorldMesh(lv); foreach (var o in lv.Obstacles)
                {
                    if (o.Kind != ObstacleKind.Pots) continue; var s = new Sim(lv); s.Ground = w.LandAt; s.Water = w.WaterAt; s.Step(new Vector2(0, .01f)); s.Ball.S = o.S - 5; s.Ball.P = lv.At(o.S - 5).At(0, Sim.R); s.Ball.V = lv.At(o.S - 5).F * 14; float x = Vector3.Dot(o.F.P - lv.At(o.S).P, o.F.R);
                    for (int i = 0; i < 100; i++) s.Step(AutoPilot.Steer(s, x, 14)); if (!Had(s, Ev.Smash)) continue; for (int i = 0; i < 120 * 6; i++) o.Step(0, Sim.Dt, s.Ball);
                    var parts = new List<Part>(); o.Parts(0, parts); foreach (var p in parts)
                    {
                        seen++; float place = o.S, land = w.LandAt(p.P.X, p.P.Z); if (lv.TouchTrack(p.P, .46f, ref place, out _, out float deep)) { onTrack++; Assert.Less(deep, .12f, "a pot is inside the track, level " + n); }
                        else Assert.Greater(p.P.Y, System.Math.Min(land, w.WaterAt(p.P.X, p.P.Z) > land ? land : 1e9f) - .1f, "a pot is under the land, level " + n);
                    }
                }
            }
            Assert.Greater(seen, 60); Assert.Greater(onTrack, 10);
        }
        [Test] public void AnimalsComplainWhenTheBallHitsThem()
        {
            var lv = First(ObstacleKind.Zebra, out var o); int cries = 0; for (int go = 0; go < 12; go++)
            {
                var s = new Sim(LevelBuilder.Build(lv.Number)); s.Step(new Vector2(0, .01f)); for (int i = 0; i < go * 60; i++) { s.Step(Vector2.Zero); s.Ball.V *= .5f; } s.Ball.S = o.S - 6; s.Ball.P = lv.At(o.S - 6).At(0, Sim.R); s.Events.Clear();
                for (int i = 0; i < 240 && s.State == SimState.Rolling; i++) { s.Step(AutoPilot.Steer(s, 0, 9)); foreach (var e in s.Events) if (e.Kind == Ev.Animal) { cries++; Assert.AreEqual((int)Beast.Zebra, (int)e.Amount); } s.Events.Clear(); }
            }
            Assert.Greater(cries, 0);
        }
        [Test] public void PowersAreOnlyWhereTheyHelp()
        {
            int magnets = 0, all = 0; for (int n = 1; n <= 100; n++)
            {
                var lv = LevelBuilder.Build(n); all += lv.Powers.Count; foreach (var p in lv.Powers)
                { if (p.Kind == PowerKind.Magnet) { magnets++; Assert.GreaterOrEqual(LevelBuilder.CoinsAfter(lv, p.S), 6, "magnet without coins, level " + n); } if (p.Kind == PowerKind.Shield) Assert.IsTrue(LevelBuilder.DangerAfter(lv, p.S), "shield without danger, level " + n); }
            }
            TestContext.WriteLine($"start of all levels: x{magnets} magnets of {all}"); Assert.Greater(magnets, 25); Assert.Greater(all, 120);
        }
        [Test] public void TheClockStopsAtTheFinishLine()
        {
            var s = New(5); var f = s.Level.At(s.Level.FinishS - 1); s.Step(new Vector2(0, .01f)); s.Ball.S = s.Level.FinishS - 1; s.Ball.P = f.At(0, Sim.R); s.Ball.V = f.F * 12; while (s.State == SimState.Rolling) s.Step(Vector2.Zero);
            float left = s.TimeLeft; Assert.AreEqual(SimState.Jumping, s.State); Assert.Greater(left, 1); for (int i = 0; i < 1200 && s.State != SimState.Won; i++) { s.Step(Vector2.Zero); Assert.AreEqual(left, s.TimeLeft); } Assert.AreEqual(SimState.Won, s.State);
        }
        /// <summary>Rolling through the finish must never feel like braking, and the landing ends on a step.</summary>
        [Test] public void TheFinishKeepsTheSpeedAndTheLandingRollsOut([Values(4f, 9f, 14f, 19f)] float speed)
        {
            var s = New(1); var f = s.Level.At(s.Level.FinishS - 1); s.Step(new Vector2(0, .01f)); s.Ball.S = s.Level.FinishS - 1; s.Ball.P = f.At(0, Sim.R); s.Ball.V = f.F * speed; float was = speed, dip = 0; int lands = 0; float time = 0;
            for (int i = 0; i < 1200 && s.State != SimState.Won; i++)
            {
                s.Step(Vector2.Zero); time += Sim.Dt; float v = s.Ball.V.Length(); if (s.Ball.S < s.Level.FinishS + 18) { dip = System.Math.Max(dip, was - v); was = System.Math.Max(was, v); }
                foreach (var e in s.Events) if (e.Kind == Ev.Land && s.Ball.S > s.Level.FinishS + 28) lands++; s.Events.Clear();
            }
            Assert.AreEqual(SimState.Won, s.State); Assert.Less(dip, .35f, "slows down at the finish"); Assert.GreaterOrEqual(lands, 2, "no bounce"); Assert.Less(s.Ball.V.Length(), 1f); Assert.Less(time, 8);
            var pad = s.Level.Pads[s.Mult - 1]; Assert.LessOrEqual(System.Math.Abs(Vector3.Dot(s.Ball.P - pad.F.P, pad.F.F)), pad.HalfLen + .01f); TestContext.WriteLine($"start {speed}: x{s.Mult} after {time:0.0} s, {lands} bounces");
        }
        [Test] public void AWildSwipeAtTheFinishStillLandsOnTheSteps()
        {
            for (int n = 1; n <= 100; n += 11) foreach (float way in new[] { -4f, 1.5f })
            {
                var s = new Sim(LevelBuilder.Build(n)); var bot = new AutoPilot(s, LevelBuilder.Build(n)); float jump = 0;
                while (s.Time < 140 && (s.State == SimState.Ready || s.State == SimState.Rolling || s.State == SimState.Jumping))
                { var u = bot.Next(); if (s.State == SimState.Jumping) u = new Vector2(way * Sim.Dt, 0); var p = s.Ball.P; s.Step(u); s.Events.Clear(); jump = System.Math.Max(jump, (s.Ball.P - p).Length()); }
                Assert.AreEqual(SimState.Won, s.State, "level " + n); Assert.Less(jump, 1f, "ball was moved by hand, level " + n + " way " + way);
            }
        }
        [Test] public void ABallThatRollsStraightOnTakesOneOfTheTwoWays()
        {
            int forks = 0; for (int n = 1; n <= 100; n++)
            {
                var lv = LevelBuilder.Build(n); foreach (var k in lv.Forks) foreach (float x in new[] { -.8f, -.2f, .2f, .8f }) foreach (float v in new[] { 7f, 12f, 17f })
                {
                    forks++; var s = new Sim(lv); s.Restart(); s.Step(new Vector2(0, .01f)); var f = lv.At(k.S0 - 3); s.Ball.S = k.S0 - 3; s.Ball.P = f.At(x, Sim.R); s.Ball.V = f.F * v; s.BossOn = false; s.RivalS = 3;
                    while (s.Ball.S < k.S1 && s.State == SimState.Rolling && s.Time < 20) { float now = Vector3.Dot(s.Ball.V, lv.At(s.Ball.S).F); s.Step(new Vector2(0, M.Clamp((v - now) * .004f, 0, .03f))); s.Events.Clear(); }
                    Assert.IsTrue(s.State == SimState.Rolling && s.Ball.S >= k.S1, $"level {n}, fork at {k.S0}, side {x}, speed {v}: {s.State} at {s.Ball.S}");
                }
            }
            Assert.Greater(forks, 100);
        }
        [Test] public void GoingOnAfterTimeIsUpLeavesEnoughTime()
        {
            for (int n = 1; n <= 100; n++)
            {
                var lv = LevelBuilder.Build(n); if (lv.TimeLimit <= 0 || lv.Kind == LevelKind.Bonus) continue;
                for (int c = 0; c < lv.Checkpoints.Count; c++)
                {
                    var s = new Sim(LevelBuilder.Build(n)) { LastCheckpoint = c, PlayTime = lv.TimeLimit }; s.Continue(); var bot = new AutoPilot(s, LevelBuilder.Build(n));
                    while (s.Time < 60 && (s.State == SimState.Ready || s.State == SimState.Rolling)) { s.Step(bot.Next()); s.Events.Clear(); }
                    Assert.AreEqual(SimState.Jumping, s.State, $"level {n} from checkpoint {c}: {s.Why}"); Assert.Greater(s.TimeLeft, 1.5f, $"level {n} from checkpoint {c}");
                }
            }
        }
        [Test] public void EverySpringLandsOnTheTrack()
        {
            int seen = 0; for (int n = 1; n <= 20; n++)
            {
                var lv = LevelBuilder.Build(n); foreach (var o in lv.Obstacles)
                {
                    if (o.Kind != ObstacleKind.Spring) continue; seen++; var s = new Sim(LevelBuilder.Build(n)); s.Step(new Vector2(0, .01f)); s.Ball.S = o.S - 5; s.Ball.P = lv.At(o.S - 5).At(0, Sim.R); s.Ball.V = lv.At(o.S - 5).F * 11; bool up = false, down = false;
                    for (int i = 0; i < 120 * 5 && !down && s.State == SimState.Rolling; i++) { s.Step(up ? Vector2.Zero : AutoPilot.Steer(s, 0, 11)); up |= Had(s, Ev.Spring); if (up && s.Ball.S > o.S + 6 && s.Ball.Grounded) down = true; }
                    Assert.IsTrue(up, "spring not touched, level " + n + " at " + o.S); Assert.IsTrue(down, "spring throws the ball off, level " + n + " at " + o.S);
                }
            }
            Assert.Greater(seen, 3);
        }
        [Test] public void NoBallEverBreaksTheNumbers()
        {
            // Wild swipes on every level: the ball stays a real place in the world.
            for (int n = 1; n <= 20; n++) { var s = New(n); var w = new WorldMesh(s.Level); s.Ground = w.LandAt; s.Water = w.WaterAt; s.PushOut = w.PushOut; var r = new System.Random(n); for (int i = 0; i < 120 * 12; i++) { s.Step(new Vector2((float)r.NextDouble() - .5f, (float)r.NextDouble() - .3f) * .12f); Assert.IsTrue(!float.IsNaN(s.Ball.P.LengthSquared()) && s.Ball.V.Length() < 60, "level " + n); if (s.State == SimState.Fell && s.CanContinue && i % 200 == 0) s.Continue(); } }
        }
    }
}
