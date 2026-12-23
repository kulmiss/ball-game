using System.Numerics;
using BallGame.Core;
using NUnit.Framework;

namespace BallGame.Tests
{
    public class CameraTests
    {
        const float Frame = 1 / 60f;

        /// <summary>Hits and jumps slow the game down for a moment. It must always run at normal speed again.</summary>
        [Test] public void SlowMotionEnds([Values(Ev.Hit, Ev.ShieldBreak, Ev.Caught, Ev.Finish, Ev.PadLand)] Ev kind, [Values(2f, 14f, 60f)] float amount)
        {
            var rig = new CameraRig(); float low = 1, pace = 1; rig.On(new SimEvent { Kind = kind, Amount = amount });
            for (float t = 0; t < 1.6f; t += Frame) { pace = rig.Pace(Frame); low = System.Math.Min(low, pace); }
            Assert.Less(low, .5f, "no slow motion"); Assert.Greater(pace, .98f, "still slow after 1.6 seconds");
        }
        /// <summary>A late picture must not make the ball jump on the screen.</summary>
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
    }
}
