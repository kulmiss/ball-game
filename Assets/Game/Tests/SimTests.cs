using System.Numerics;
using BallGame.Core;
using NUnit.Framework;

namespace BallGame.Tests
{
    public class SimTests
    {
        static Sim New(int n) => new Sim(LevelBuilder.Build(n));
        static void Run(Sim s, float seconds, Vector2 swipePerSecond) { for (int i = 0; i < seconds / Sim.Dt; i++) s.Step(swipePerSecond * Sim.Dt); }

        [Test] public void BallWaitsForTheFirstSwipe() { var s = New(1); var p = s.Ball.P; Run(s, 2, Vector2.Zero); Assert.AreEqual(SimState.Ready, s.State); Assert.Less((s.Ball.P - p).Length(), 0.01f); }
        [Test] public void SwipeUpRollsForwardAndSwipeDownBrakes()
        { var s = New(1); Run(s, 0.6f, new Vector2(0, 2)); float v = s.Ball.V.Length(); Assert.Greater(v, 5f); Run(s, 0.6f, new Vector2(0, -2)); Assert.Less(s.Ball.V.Length(), v * 0.5f); }
        [Test] public void SwipeRightGoesRight()
        { var s = New(2); s.Step(new Vector2(0.001f, 0)); Run(s, 0.15f, new Vector2(1.5f, 0)); var f = s.Level.At(s.Ball.S); Assert.Greater(Vector3.Dot(s.Ball.P - f.P, f.R), 0.2f); }
        [Test] public void SpeedStaysUnderTheLimit() { var s = New(1); float top = 0; for (int i = 0; i < 1200 && s.State == SimState.Rolling | s.State == SimState.Ready; i++) { s.Step(new Vector2(0, 0.05f)); if (s.State == SimState.Rolling) top = System.Math.Max(top, s.Ball.V.Length()); } Assert.Less(top, s.Feel.MaxSpeed + 5f); Assert.Greater(top, s.Feel.MaxSpeed * 0.7f); }
        [Test] public void LeavingTheTrackIsAFallAndContinueWorks()
        {
            var s = New(5); s.Step(new Vector2(0, 0.1f)); s.Ball.P += s.Level.At(s.Ball.S).R * 9; Run(s, 3, Vector2.Zero); Assert.AreEqual(SimState.Fell, s.State);
            s.Continue(); Assert.AreEqual(SimState.Ready, s.State); Assert.AreEqual(1, s.Falls); Run(s, 1, Vector2.Zero); Assert.AreEqual(SimState.Ready, s.State);
        }
        [Test] public void ShieldBlocksOneHit()
        {
            // Roll straight into obstacles until one hits, with and without a shield.
            for (int n = 3; n < 20; n++)
            {
                var a = New(n); int hits = 0; for (int i = 0; i < 120 * 30 && a.State != SimState.Fell && a.State != SimState.Won && hits == 0; i++) { a.Step(AutoPilot.Steer(a, 0, 9)); foreach (var e in a.Events) if (e.Kind == Ev.Hit) hits++; a.Events.Clear(); }
                if (hits == 0) continue; float at = a.Time;
                var b = New(n); b.Shield = true; bool broke = false; hits = 0; while (b.Time < at + 0.01f) { b.Step(AutoPilot.Steer(b, 0, 9)); foreach (var e in b.Events) { if (e.Kind == Ev.Hit) hits++; if (e.Kind == Ev.ShieldBreak) broke = true; } b.Events.Clear(); }
                Assert.IsTrue(broke); Assert.AreEqual(0, hits); Assert.IsFalse(b.Shield); return;
            }
            Assert.Fail("no hit found");
        }
        [Test] public void BossCatchesABallThatStops() { foreach (int n in new[] { 20, 80, 100 }) { var s = New(n); s.Step(new Vector2(0, 0.01f)); Run(s, 12, Vector2.Zero); Assert.AreEqual(SimState.Fell, s.State, "level " + n); } }
        [Test] public void BonusLevelEndsWhenTimeIsUp() { var s = New(9); s.Step(new Vector2(0, 0.001f)); for (int i = 0; i < 120 * 40 && s.State == SimState.Rolling; i++) { s.Step(Vector2.Zero); s.Ball.V *= 0.9f; } Assert.AreEqual(SimState.TimeUp, s.State); }
        [Test] public void SwipingDownAtTheStartDoesNotRollOffTheBack() { var s = New(1); Run(s, 6, new Vector2(0, -3)); Assert.AreEqual(SimState.Rolling, s.State); Assert.Greater(s.Ball.S, 0.5f); }
        static Sim AtTheJump(int n) { var s = New(n); s.Ball.P = s.Level.At(s.Level.FinishS + 1).At(0, Sim.R); s.Ball.S = s.Level.FinishS + 1; s.Step(new Vector2(0, 0.001f)); for (int i = 0; i < 60 && s.State == SimState.Rolling; i++) s.Step(Vector2.Zero); Assert.AreEqual(SimState.Jumping, s.State); return s; }
        [Test] public void TheFinishAlwaysEndsWithTheBallOnAPad()
        {
            foreach (int n in new[] { 1, 20, 63 }) for (int way = 0; way < 4; way++)
            {
                // Swipes hard, never swipes, stops on the ramp, or flies off to the side.
                var s = AtTheJump(n); for (int i = 0; i < 120 * 14 && s.State == SimState.Jumping; i++) { s.Step(way == 0 ? new Vector2(0, 0.03f) : Vector2.Zero); if (way == 2) s.Ball.V *= 0.9f; if (way == 3 && s.Ball.S > s.Level.FinishS + 31) s.Ball.V += s.Level.At(s.Ball.S).R * 1.5f; }
                Assert.AreEqual(SimState.Won, s.State, $"level {n} way {way}"); Run(s, 3, Vector2.Zero); float y = s.Level.Pads[0].F.P.Y + Sim.R; Assert.AreEqual(y, s.Ball.P.Y, 0.4f, $"level {n} way {way} is not on a pad"); Assert.GreaterOrEqual(s.Mult, 1);
            }
        }
        [Test] public void AfterAContinueTheBossWaitsForTheFirstSwipe() { var s = New(20); s.Step(new Vector2(0, 0.01f)); Run(s, 12, Vector2.Zero); Assert.AreEqual(SimState.Fell, s.State); s.Continue(); Assert.IsFalse(s.BossOn); float at = s.BossS; Run(s, 3, Vector2.Zero); Assert.AreEqual(at, s.BossS); Assert.AreEqual(SimState.Ready, s.State); }
        [Test] public void AFingerMovementIsSpreadButNotLost()
        {
            var s = New(1); s.Advance(1 / 60f, new Vector2(0, 0.3f)); float first = s.Ball.V.Length(); for (int i = 0; i < 15; i++) s.Advance(1 / 60f, Vector2.Zero); float all = s.Ball.V.Length();
            var h = New(1); h.Step(new Vector2(0, 0.3f)); for (int i = 0; i < 31; i++) h.Step(Vector2.Zero); Assert.Less(first, all * 0.6f); Assert.AreEqual(h.Ball.V.Length(), all, 0.25f);
        }
        [Test] public void FrameRateDoesNotChangeTheResult()
        {
            Vector3 At(float fps) { var s = New(1); for (int i = 0; i < 2 * fps; i++) s.Advance(1 / fps, new Vector2(0.1f, 0.8f) / fps); return s.Ball.P; }
            Assert.Less((At(30) - At(60)).Length(), 0.6f); Assert.Less((At(60) - At(120)).Length(), 0.6f);
        }
        [Test] public void TheClockStopsAtTheFinishAlsoInTheAir()
        {
            var s = New(5); s.Step(new Vector2(0, .1f)); s.Ball.P = s.Level.At(s.Level.FinishS + 2).At(0, 3); s.Ball.S = s.Level.FinishS + 2; s.Ball.V = Vector3.UnitY * 3; s.PlayTime = s.Level.TimeLimit - .01f;
            for (int i = 0; i < 240 && s.State == SimState.Rolling; i++) s.Step(Vector2.Zero); Assert.AreEqual(SimState.Jumping, s.State);
        }
        [Test] public void ABallInTheAirWhenTheTimeEndsStaysOnTheLand()
        {
            var s = New(9); s.Ground = (x, z) => s.Level.At(3).P.Y - 6; s.Step(new Vector2(0, .1f)); s.Ball.P += s.Level.At(s.Ball.S).R * 9; s.PlayTime = s.Level.TimeLimit; s.Step(Vector2.Zero); Assert.AreEqual(SimState.TimeUp, s.State);
            Run(s, 4, Vector2.Zero); Assert.AreEqual(s.Level.At(3).P.Y - 6 + s.Size, s.Ball.P.Y, .01f);
        }
        [Test] public void NoCheckpointIsFarAway()
        {
            for (int n = 1; n <= 100; n++)
            {
                var lv = LevelBuilder.Build(n); if (lv.Kind == LevelKind.Bonus) continue; float last = lv.Checkpoints[0].S;
                for (int i = 1; i <= lv.Checkpoints.Count; i++) { float s = i < lv.Checkpoints.Count ? lv.Checkpoints[i].S : lv.FinishS; Assert.Greater(s, last + 10, "level " + n); Assert.LessOrEqual(s - last, 130, "level " + n); last = s; }
            }
        }
        /// <summary>The most important test: every level can be finished, every time.</summary>
        [Test, Parallelizable(ParallelScope.Children)] public void ARobotCanFinishEveryLevel([Range(1, 100)] int n)
        {
            var s = New(n); var bot = new AutoPilot(s, LevelBuilder.Build(n)); while (s.Time < 90 && s.State != SimState.Won && s.State != SimState.Fell && s.State != SimState.TimeUp) { s.Step(bot.Next()); s.Events.Clear(); }
            Assert.AreEqual(SimState.Won, s.State, $"stopped at {s.Ball.S:0} of {s.Level.FinishS}"); Assert.GreaterOrEqual(s.CoinsTaken, s.Level.Coins.Count * 0.5f);
        }
        /// <summary>The ball never jumps to another place in one moment, also not when its protection ends inside something.</summary>
        [Test] public void AJetUnderTheBallPushesItSoftly()
        {
            var lv = LevelBuilder.Build(11); int hits = 0; var s = new Sim(lv);
            foreach (var o in lv.Obstacles) if (o.Kind == ObstacleKind.Geyser) for (int go = 0; go < 60; go++)
            {
                s.Restart(); var f = lv.At(o.S); s.State = SimState.Rolling; s.Time = go * .1f; s.Ball.P = f.At((go % 7 - 3) * .5f, .5f); s.Ball.S = o.S; s.Ball.V = Vector3.Zero; var was = s.Ball.P;
                for (int i = 0; i < 300 && s.State == SimState.Rolling; i++) { s.Step(Vector2.Zero); float far = (s.Ball.P - was).Length(); if (far > .1f) hits++; if (i > 5) Assert.Less(far, .5f, "jet at " + o.S + " try " + go); was = s.Ball.P; }
            }
            Assert.Greater(hits, 0);
        }
        [Test] public void AHiddenPathNeverThrowsTheBall()
        {
            var lv = LevelBuilder.Build(7); lv.Obstacles.Clear(); var path = lv.Ribbons.Find(b => b.Style == 3); Assert.IsNotNull(path); var mid = lv.At(lv.LanternS); float side = Vector3.Dot(lv.Lantern.Value - mid.P, mid.R) < 0 ? -1 : 1; var s = new Sim(lv);
            foreach (float speed in new[] { 6f, 18f }) for (float off = -.4f; off < 1.5f; off += .05f) for (float at = path.S0 + 13; at < path.S1 - 4; at += 4)
            {
                s.Restart(); var f = lv.At(at); s.State = SimState.Rolling; s.Ball.P = f.At(side * (f.W - off), .5f); s.Ball.S = at; s.Ball.V = f.F * speed; var was = s.Ball.P;
                for (int i = 0; i < 400 && s.Ball.S < path.S1 && s.State == SimState.Rolling; i++) { s.Step(Vector2.Zero); Assert.Less(s.Ball.P.Y - was.Y, .2f, "speed " + speed + " from the edge " + off + " at " + at); was = s.Ball.P; }
            }
        }
        [Test] public void TheBallNeverJumpsInOneMoment([Values(71, 77, 90, 94, 95)] int n, [Values(0, 1, 2)] int seed)
        {
            var s = new Sim(LevelBuilder.Build(n)); var bot = new AutoPilot(s, LevelBuilder.Build(n)) { Noise = .3f * seed, React = seed * 6, Seed = (uint)(n * 9 + seed) };
            for (int i = 0; i < 120 * 60 && s.State != SimState.Won && s.State != SimState.Fell; i++)
            {
                if (i % 200 == 0) s.GhostT = 1.2f; var was = s.Ball.P; s.Step(bot.Next()); if (s.State == SimState.Rolling) Assert.Less((s.Ball.P - was - s.Ball.V * Sim.Dt).Length(), .45f, "at " + s.Ball.S);
            }
        }
        /// <summary>A rolling log or a motorbike never becomes solid so close to the ball that there is no time to move aside.</summary>
        [Test] public void NothingAppearsRightBeforeTheBall([Values(13, 68, 70, 71, 95)] int n, [Values(0, 1, 2, 3)] int seed)
        {
            var s = new Sim(LevelBuilder.Build(n)) { Time = seed * 1.3f }; var bot = new AutoPilot(s, LevelBuilder.Build(n)) { Noise = .2f * seed, React = seed * 6, Seed = (uint)(n * 9 + seed) }; var was = new System.Collections.Generic.HashSet<(int, int)>();
            for (int i = 0; i < 120 * 60 && s.State != SimState.Won && s.State != SimState.Fell; i++)
            {
                s.Step(bot.Next()); for (int k = 0; k < s.Level.Obstacles.Count; k++)
                {
                    var o = s.Level.Obstacles[k]; if (o.Kind != ObstacleKind.Boda && o.Kind != ObstacleKind.Log) continue;
                    for (int j = 0; j < o.Shapes.Length; j++) { if (!o.Shapes[j].On || !o.Shapes[j].HasPrev) was.Remove((k, j)); else if (was.Add((k, j))) Assert.Greater((o.Shapes[j].P - s.Ball.P).Length(), 8, o.Kind + " at " + s.Ball.S); }
                }
            }
        }
        /// <summary>Even the wildest swipe does not make the ball faster than it may be.</summary>
        [Test] public void AWildSwipeDoesNotShootTheBallAway([Values(1, 5, 27, 75)] int n, [Values(-4f, 4f)] float x, [Values(-4f, 4f)] float y)
        {
            var s = new Sim(LevelBuilder.Build(n)); for (int i = 0; i < 600 && s.State != SimState.Fell; i++) { s.Advance(1 / 60f, i < 60 ? new Vector2(0, .05f) : new Vector2(x, y)); Assert.Less(new Vector2(s.Ball.V.X, s.Ball.V.Z).Length(), 42, "at " + s.Ball.S); }
        }
    }
}
