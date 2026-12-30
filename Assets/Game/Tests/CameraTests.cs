using System.Numerics;
using BallGame.Core;
using NUnit.Framework;

namespace BallGame.Tests
{
    public class CameraTests
    {
        const float Frame = 1 / 60f;

        /// <summary>A late picture must not make the ball jump on the screen.</summary>
        [Test] public void TheCameraNeverMakesASuddenStep()
        {
            foreach (int n in new[] { 1, 4, 14, 20, 45 })
            {
                var lv = LevelBuilder.Build(n); var s = new Sim(lv); var rig = new CameraRig(); var bot = new AutoPilot(s, LevelBuilder.Build(n)); Vector3 was = default, move = default; int won = 0;
                for (int i = 0; i < 60 * 100 && won < 200 && s.State != SimState.Fell; i++)
                {
                    s.Events.Clear(); s.Step(bot.Next()); s.Step(bot.Next()); foreach (var e in s.Events) rig.On(e); rig.Shake = 0; rig.Update(s, s.Ball.P, 1 / 60f);
                    var now = rig.Pos - was; if (i > 3) Assert.Less((now - move).Length(), .7f, "level " + n + " at " + s.Ball.S + " " + s.State); was = rig.Pos; move = now; if (s.State == SimState.Won) won++;
                }
                Assert.AreEqual(SimState.Won, s.State, "level " + n);
            }
        }
        [Test] public void AHiccupDoesNotMoveTheCameraOffItsPath()
        {
            var even = Run(false); var rough = Run(true); Assert.Less((even - rough).Length(), .02f);
            Vector3 Run(bool hiccup)
            {
                var s = new Sim(LevelBuilder.Build(1)); var rig = new CameraRig(); rig.Snap(); var start = s.Ball.P; float t = 0; void Go(float dt) { t += dt; rig.Update(s, start + new Vector3(0, 0, t * 12), dt); }
                Go(Frame); for (int i = 0; i < 60; i++) Go(Frame); if (hiccup) Go(Frame * 3); else for (int i = 0; i < 3; i++) Go(Frame); return rig.Pos;
            }
        }
        /// <summary>The camera may lean in turns, but only a little, and it stands straight again after the finish.</summary>
        [Test] public void CameraComesUpright([Values(1, 4, 8, 13, 20, 47)] int n)
        {
            var s = new Sim(LevelBuilder.Build(n)); var bot = new AutoPilot(s, LevelBuilder.Build(n)); var rig = new CameraRig(); rig.Snap(true); float most = 0;
            while (s.State != SimState.Won && s.State != SimState.Fell && s.Time < 90) { for (int i = 0; i < 2; i++) s.Step(bot.Next()); Show(); most = System.Math.Max(most, Tilt()); }
            Assert.AreEqual(SimState.Won, s.State); Assert.Less(most, .16f, "leans too far");
            for (int i = 0; i < 150; i++) { s.Step(Vector2.Zero); s.Step(Vector2.Zero); Show(); }
            Assert.Less(Tilt(), .01f, "still tilted after the finish"); Assert.IsFalse(float.IsNaN(rig.Pos.X + rig.Look.X + rig.Fov));
            void Show() { foreach (var e in s.Events) rig.On(e); s.Events.Clear(); rig.Update(s, s.Ball.P, Frame); }
            float Tilt() => new Vector2(rig.UpDir.X, rig.UpDir.Z).Length();
        }
        /// <summary>A boss close behind the ball must not stand between the ball and the camera.</summary>
        [Test] public void TheBossDoesNotHideTheBall([Values(14, 20, 80, 100)] int n, [Values(5f, 7f, 9f)] float gap)
        {
            var s = new Sim(LevelBuilder.Build(n)); var bot = new AutoPilot(s, LevelBuilder.Build(n)); var rig = new CameraRig(); rig.Snap(); int hidden = 0, all = 0;
            while (s.State != SimState.Won && s.State != SimState.Jumping && s.Time < 60)
            {
                s.Step(bot.Next()); if (s.BossOn) s.BossS = System.Math.Min(s.Ball.S - gap, s.BossS + .3f); s.Events.Clear(); rig.Update(s, s.Ball.P, Frame / 2);
                if (!s.BossOn || s.State != SimState.Rolling || s.Ball.S < 40) continue;
                bool ball = n == 14 || n == 100; var f = s.Level.At(s.BossMid); var half = n == 20 ? new Vector3(1.2f, 1.7f, 3.3f) : new Vector3(1.4f, 2, 3.3f); var c = f.At(0, ball ? 2.4f : half.Y); all++;
                for (int q = 1; q < 50; q++) { var p = Vector3.Lerp(s.Ball.P, rig.Pos, q / 50f) - c; if (ball ? p.Length() < 2.4f : System.Math.Abs(Vector3.Dot(p, f.R)) < half.X && System.Math.Abs(Vector3.Dot(p, f.U)) < half.Y && System.Math.Abs(Vector3.Dot(p, f.F)) < half.Z) { hidden++; break; } }
            }
            Assert.Greater(all, 500); Assert.Less(hidden, all * .04f, $"hidden {hidden} of {all}");
        }
        /// <summary>At the start the boss is still far behind, so the view stays low.</summary>
        [Test] public void TheViewStaysLowWhileTheBossIsFar([Values(14, 20, 80, 100)] int n)
        {
            var s = new Sim(LevelBuilder.Build(n)); var rig = new CameraRig(); rig.Snap(); s.Step(new Vector2(0, .05f)); Assert.IsTrue(s.BossOn);
            for (int i = 0; i < 40; i++) { s.Step(Vector2.Zero); rig.Update(s, s.Ball.P, Frame); if (s.Ball.S - s.BossS > 13) Assert.Less(rig.Pos.Y - s.Ball.P.Y, 11.5f); }
        }
    }
}
