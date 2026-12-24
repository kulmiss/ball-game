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
