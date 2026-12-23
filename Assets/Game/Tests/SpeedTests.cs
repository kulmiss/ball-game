using BallGame.Core;
using NUnit.Framework;

namespace BallGame.Tests
{
    public class SpeedTests
    {
        /// <summary>Plays for a while on a phone whose picture time depends on the detail.</summary>
        static SpeedGuard Run(System.Func<int, float> ms, int start = SpeedGuard.Start) { var g = new SpeedGuard(start); for (int i = 0; i < 6000; i++) g.Frame(ms(g.Detail) / 1000f); return g; }
        [Test] public void AFastPhoneKeepsItsDetail() => Assert.AreEqual(3, Run(d => 16.7f).Detail);
        [Test] public void ASlowPhoneGoesDownUntilItIsSmooth() => Assert.AreEqual(1, Run(d => new[] { 14f, 17, 24, 31, 40 }[d]).Detail);
        [Test] public void AVerySlowPhoneGoesToTheLowest() => Assert.AreEqual(0, Run(d => new[] { 25f, 33, 44, 58, 75 }[d]).Detail);
        [Test] public void APhoneLockedToThirtyKeepsItsDetail() => Assert.AreEqual(3, Run(d => 33.3f).Detail);
        [Test] public void OneHiccupChangesNothing() { var g = new SpeedGuard(3); for (int i = 0; i < 3000; i++) Assert.IsFalse(g.Frame(i % 400 == 0 ? .12f : .0167f)); }
        [Test] public void FastScreensGetTheirFullSpeed() { Assert.AreEqual((60, 60, 90, 120, 120, 60), (new RateGuard(60, true).Target, new RateGuard(59.94f, true).Target, new RateGuard(90, true).Target, new RateGuard(120, true).Target, new RateGuard(240, true).Target, new RateGuard(120, false).Target)); Assert.AreEqual(72, new RateGuard(144, true).Target); }
        [Test] public void ASlowPhoneWithAFastScreenGoesBackTo60() { var g = new RateGuard(120, true); int n = 0; for (int i = 0; i < 2000; i++) if (g.Frame(1 / 120f)) n++; Assert.AreEqual((0, 120), (n, g.Target)); for (int i = 0; i < 2000; i++) if (g.Frame(1 / 85f)) n++; Assert.AreEqual((1, 60), (n, g.Target)); }
        [Test] public void TheFirstMomentsDoNotCount() { var g = new SpeedGuard(3); for (int k = 0; k < 20; k++) { g.Rest(); for (int i = 0; i < 25; i++) Assert.IsFalse(g.Frame(.05f)); } }
    }
}
