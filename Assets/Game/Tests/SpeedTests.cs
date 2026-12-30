using System;
using System.Numerics;
using BallGame.Core;
using NUnit.Framework;

namespace BallGame.Tests
{
    public class SpeedTests
    {
        /// <summary>Plays twelve levels on a phone. ms: how long one picture takes at a detail if nothing holds it back.</summary>
        static SpeedGuard Run(System.Func<int, float> ms, int start = 3, float screen = 60, bool keep = false, float cap = 0, int levels = 12)
        {
            var g = new SpeedGuard(start, screen, keep); for (int l = 0; l < levels; l++) { g.NextLevel(); for (float t = 0; t < 40;) { float dt = System.Math.Max(System.Math.Max(ms(g.Detail), cap), 1000f / g.Target) / 1000f; g.Frame(dt); t += dt; } } return g;
        }
        [Test] public void AFastPhoneGetsMoreDetail() => Assert.AreEqual(4, Run(d => 8f).Detail);
        [Test] public void ASlowPhoneGoesDownUntilItIsSmooth() => Assert.AreEqual(1, Run(d => new[] { 14f, 17, 24, 31, 40, 60 }[d]).Detail);
        [Test] public void AVerySlowPhoneGoesToTheLowest() => Assert.AreEqual(0, Run(d => new[] { 25f, 33, 44, 58, 75, 99 }[d]).Detail);
        [Test] public void APhoneLockedToThirtyKeepsItsDetail() => Assert.AreEqual(3, Run(d => 33.3f).Detail);
        [Test] public void OneHiccupChangesNothing() { var g = new SpeedGuard(3); for (int i = 0; i < 3000; i++) Assert.IsFalse(g.Frame(i % 400 == 0 ? .12f : .0167f)); }
        [Test] public void OneSlowStretchKeepsAFastScreenFast()
        { var g = new SpeedGuard(5, 120); for (int i = 0; i < 1200; i++) g.Frame(1 / 120f); for (float t = 0; t < 1.2f; t += .02f) Assert.IsFalse(g.Frame(.02f)); for (int i = 0; i < 4000; i++) Assert.IsFalse(g.Frame(1 / 120f)); Assert.AreEqual((5, 120), (g.Detail, g.Target)); }
        [Test] public void FastScreensGetTheirFullSpeed() { foreach (var (s, r) in new[] { (60f, 60), (59.94f, 60), (48f, 60), (90f, 90), (120f, 120), (119.9f, 120), (240f, 120), (144f, 72), (165f, 83) }) Assert.AreEqual(r, SpeedGuard.RateFor(s), s + " Hz"); }
        [Test] public void AStrongPhoneKeepsEverything() { var g = Run(d => 5f, 5, 120); Assert.AreEqual((5, 120), (g.Detail, g.Target)); }
        [Test] public void AFastScreenGivesUpDetailBeforeSpeed() { var g = Run(d => new[] { 3f, 4, 5, 7, 9.8f, 12 }[d], 5, 120); Assert.AreEqual((3, 120), (g.Detail, g.Target)); }
        [Test] public void APhoneThatCannotShow120GetsAnEven60() { var g = Run(d => new[] { 6f, 8, 10, 12, 14, 16 }[d], 4, 120); Assert.AreEqual(60, g.Target); Assert.GreaterOrEqual(g.Detail, 4); Assert.IsTrue(g.GaveUpSpeed); }
        [Test] public void ABatterySaverAt60DoesNotCostDetail() { var g = Run(d => 5f, 5, 120, false, 16.7f); Assert.AreEqual((5, 60), (g.Detail, g.Target)); }
        [Test] public void TheChosenDetailIsNeverChanged() { var g = Run(d => 14f, 5, 120, true); Assert.AreEqual((5, 60), (g.Detail, g.Target)); g = Run(d => 40f, 5, 60, true); Assert.AreEqual(5, g.Detail); }
        [Test] public void AfterAWarmSpellTheSpeedComesBack()
        { var g = new SpeedGuard(4, 120); void Play(float ms, int levels) { for (int l = 0; l < levels; l++) { g.NextLevel(); for (float t = 0; t < 40;) { float dt = System.Math.Max(ms, 1000f / g.Target) / 1000f; g.Frame(dt); t += dt; } } } Play(6, 1); Play(15, 1); Assert.AreEqual(60, g.Target); Play(6, 6); Assert.AreEqual(120, g.Target); Assert.GreaterOrEqual(g.Detail, 4); }
        [Test] public void ItSettlesInsteadOfJumpingUpAndDown() { var g = new SpeedGuard(4, 120); int changes = 0; for (int l = 0; l < 60; l++) { if (l == 30) { Assert.LessOrEqual(changes, 16); changes = 0; } if (g.NextLevel()) changes++; for (float t = 0; t < 40;) { float dt = System.Math.Max(new[] { 6f, 8, 10, 12, 15, 24 }[g.Detail], 1000f / g.Target) / 1000f; if (g.Frame(dt)) changes++; t += dt; } } Assert.AreEqual(0, changes); Assert.AreEqual(60, g.Target); }
        [Test] public void TheFirstMomentsDoNotCount() { var g = new SpeedGuard(3); for (int k = 0; k < 20; k++) { g.Rest(); for (int i = 0; i < 25; i++) Assert.IsFalse(g.Frame(.05f)); } }

        [Test] public void TheClockIsEvenAndLosesNothing()
        {
            var r = new Rng(4); foreach (float screen in new[] { 60f, 90, 120 }) foreach (float real in new[] { screen, screen / 2, screen * 1.002f })
            {
                var c = new EvenClock(); float sum = 0, shown = 0, worst = 0, owed = 0; for (int i = 0; i < 6000; i++) { float jitter = r.Range(-.2f, .2f) / screen, dt = 1 / real + jitter - owed; owed = jitter; float e = c.Next(dt, screen); sum += dt; shown += e; if (i > 200) worst = System.Math.Max(worst, System.Math.Abs(e - 1 / real)); }
                Assert.Less(System.Math.Abs(sum - shown), 1.2f / screen); Assert.Less(worst, .07f / screen);
            }
            var d = new EvenClock(); Assert.AreEqual(.2f, d.Next(.2f, 120)); Assert.AreEqual(0, d.Next(0, 120)); Assert.AreEqual(.0125f, d.Next(.0125f, 120), 1e-6f);
        }
        [TestCase("Adreno (TM) 840", 11200, 5)] [TestCase("Adreno (TM) 750", 7400, 5)] [TestCase("Adreno (TM) 619", 5600, 2)] [TestCase("Adreno (TM) 610", 3700, 1)] [TestCase("Adreno (TM) 505", 2800, 1)]
        [TestCase("Mali-G57 MC2", 3800, 1)] [TestCase("Mali-G68", 5600, 2)] [TestCase("Mali-G78", 7500, 3)] [TestCase("Mali-G715", 11500, 4)] [TestCase("Immortalis-G925", 11500, 5)] [TestCase("Samsung Xclipse 940", 7500, 5)] [TestCase("PowerVR Rogue GE8320", 2800, 1)] [TestCase("Something new", 11500, 4)] [TestCase(null, 0, 1)]
        public void PhonesStartWithWhatTheyCanShow(string gpu, int memory, int detail) => Assert.AreEqual(detail, PhoneClass.Detail(gpu, memory));
        [TestCase(60, 60)] [TestCase(72, 144)] [TestCase(90, 90)] [TestCase(120, 120)] [TestCase(83, 165)] [TestCase(75, 75)]
        public void ThePhoneIsAskedForASpeedItHas(int target, float ask) => Assert.AreEqual(ask, SpeedGuard.RateToAsk(target, new[] { 144f, 60.000004f, 90, 120, 30, 165 }), .01f);
        /// <summary>Some screens run a little slower or faster than they say. The game must neither jerk nor run at another speed.</summary>
        [Test] public void AScreenThatIsALittleOffIsEvenToo([Values(60, 90, 120)] int screen, [Values(.95f, .98f, 1.03f)] float off)
        {
            var r = new Rng(7); var c = new EvenClock(); float sum = 0, shown = 0, was = 0, last = 0; int jerks = 0;
            for (int i = 0; i < screen * 40; i++) { float now = r.Range(-.0015f, .0015f), dt = 1 / (screen * off) + now - was; was = now; float e = c.Next(dt, screen); sum += dt; shown += e; if (i > 100 && Math.Abs(e - last) > .0012f) jerks++; last = e; }
            Assert.AreEqual(1, shown / sum, .006f); Assert.Less(jerks, 5);
        }
        /// <summary>A 90 Hz screen shows one or two steps of the rules in turn. Without care everything but the ball would tremble.</summary>
        [Test] public void MovingThingsDoNotTrembleOnFastScreens([Values(72, 90)] int fps)
        {
            var s = new Sim(LevelBuilder.Build(3)); var o = s.Level.Obstacles.Find(x => x.Kind == ObstacleKind.Hammer); s.Ball.S = o.S; float before = 0; var turn = Quaternion.Identity; float angle = 0;
            for (int i = 0; i < fps * 3; i++)
            {
                s.Advance(1f / fps, i < 20 ? new Vector2(0, .05f) : Vector2.Zero); float step = s.SeenTime - before, a = 2 * (float)Math.Acos(Math.Min(1, Math.Abs(Quaternion.Dot(turn, s.SeenSpin)))); before = s.SeenTime; turn = s.SeenSpin;
                if (i > 2) Assert.AreEqual(1f / fps, step, .0002f); if (i > fps && s.State == SimState.Rolling && s.Ball.Grounded && a > .1f && angle > .1f) Assert.Less(Math.Abs(a - angle), .25f * angle + .03f, $"the ball turns unevenly at picture {i}"); angle = a;
            }
        }
    }
}
