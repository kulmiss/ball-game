using System;
using System.Collections.Generic;
using System.Linq;
using BallGame.Core;
using NUnit.Framework;

namespace BallGame.Tests
{
    public class ProgressTests
    {
        static Progress New(int coins = 0) => new Progress(new SaveData { Coins = coins });

        [Test] public void There_are_36_balls_in_the_planned_groups()
        {
            int N(BallGroup g) => Balls.All.Count(b => b.Group == g); Assert.AreEqual(36, Balls.All.Length); Assert.AreEqual((1, 14, 8, 4, 4, 5), (N(BallGroup.Starter), N(BallGroup.Common), N(BallGroup.Rare), N(BallGroup.Legendary), N(BallGroup.Achievement), N(BallGroup.Lantern)));
            Assert.AreEqual(36, Balls.All.Select(b => b.Id).Distinct().Count()); Assert.AreEqual(11, Progress.Trails.Length);
        }
        [Test] public void FinishingOpensTheNextLevelAndKeepsTheBestStars()
        { var p = New(); var lv = LevelBuilder.Build(1); p.Finish(lv, 20, 3, 3, false); Assert.AreEqual(60, p.Data.Coins); Assert.AreEqual(2, p.Data.Unlocked); p.Finish(lv, 5, 1, 1, false); Assert.AreEqual(3, p.Data.Stars[1]); Assert.AreEqual(2, p.Data.Unlocked); }
        [Test] public void WorldBonusIsPaidOnce() { var p = New(); var b = LevelBuilder.Build(20); var r = p.Finish(b, 40, 3, 3, false); Assert.AreEqual(200, r.Coins); Assert.AreEqual(300, r.WorldBonus); Assert.IsTrue(r.OpenedWorld); Assert.IsTrue(p.WorldOpen(1)); Assert.AreEqual(0, p.Finish(b, 40, 3, 3, false).WorldBonus); }
        [Test] public void OnePlayThroughEarnsAboutWhatThePlanSays()
        { var p = New(); for (int n = 1; n <= 100; n++) { var lv = LevelBuilder.Build(n); p.Finish(lv, (int)(lv.Coins.Count * 0.9f), 3, 2, false); } TestContext.WriteLine("coins " + p.Data.Coins); Assert.That(p.Data.Coins, Is.InRange(9000, 13500)); int cost = Balls.All.Sum(b => b.Price) + Progress.Trails.Sum(t => t.Price); TestContext.WriteLine("shop " + cost); Assert.That(cost, Is.InRange(29000, 36000)); }
        [Test] public void ShopNeedsEnoughCoinsAndSellsOnce()
        { var p = New(299); int i = Balls.IndexOf("football"); Assert.AreEqual(Buy.NotEnoughCoins, p.BuyBall(i)); p.AddCoins(1); Assert.AreEqual(Buy.Ok, p.BuyBall(i)); Assert.AreEqual(0, p.Data.Coins); Assert.AreEqual("football", p.Data.Ball); Assert.AreEqual(Buy.AlreadyOwned, p.BuyBall(i)); Assert.AreEqual(Buy.NotForSale, p.BuyBall(Balls.IndexOf("lion"))); Assert.IsFalse(p.UseBall(Balls.IndexOf("gold"))); }
        [Test] public void GoalsGiveBalls() { var p = New(); var got = new List<string>(); for (int i = 1; i <= 13; i++) p.Data.Stars[i] = 3; p.Award(got); Assert.Contains("lion", got); p.Data.Lanterns[2] = true; got.Clear(); p.Award(got); Assert.AreEqual(new[] { "cloth" }, got.ToArray()); }
        [Test] public void EarnedBallsShowHowFarYouAre()
        {
            var p = New(); for (int i = 1; i <= 8; i++) p.Data.Stars[i] = 3; Assert.IsTrue(p.Goal("lion", out int have, out int need)); Assert.AreEqual((24, 35), (have, need)); p.Data.DailyClaims = 9; Assert.IsTrue(p.Goal("goldlion", out have, out need)); Assert.AreEqual((7, 7), (have, need)); Assert.IsFalse(p.Goal("football", out _, out _)); Assert.IsFalse(p.Goal("sunset", out _, out _));
        }
        [Test] public void ReminderComesTheNextEvening()
        { Assert.AreEqual(new DateTime(2027, 1, 6, 18, 0, 0), Progress.ReminderAt(new DateTime(2027, 1, 5, 0, 10, 0))); Assert.AreEqual(new DateTime(2027, 1, 1, 18, 0, 0), Progress.ReminderAt(new DateTime(2026, 12, 31, 23, 59, 0))); }
        [Test] public void DailyRewardFollowsTheCalendar()
        {
            var p = New(); int d = Progress.DayOf(new DateTime(2027, 1, 5, 23, 59, 0)), sum = 0; Assert.AreEqual(d + 1, Progress.DayOf(new DateTime(2027, 1, 6, 0, 1, 0)));
            for (int i = 0; i < 7; i++) { int day = d + i * 3; Assert.IsTrue(p.DailyReady(day)); int c = p.ClaimDaily(day); Assert.AreEqual(Progress.Daily[i], c); sum += c; Assert.AreEqual(0, p.ClaimDaily(day)); Assert.AreEqual(0, p.ClaimDaily(day - 1)); }
            Assert.AreEqual(1000, sum); Assert.AreEqual(1000, p.Data.Coins); Assert.IsTrue(p.Data.Balls.Contains("goldlion")); Assert.AreEqual(50, p.ClaimDaily(d + 100));
        }
        [Test] public void ADamagedSaveIsRepaired()
        {
            var d = new SaveData { Coins = int.MaxValue, Ball = "from a newer version", Swipe = float.NaN, LevelsDone = -4, Stars = null }; d.Balls.Add(d.Ball); d.Fails[3] = -9; var p = new Progress(d);
            Assert.AreEqual("classic", d.Ball); Assert.AreEqual(1f, d.Swipe); Assert.AreEqual(0, d.LevelsDone); Assert.AreEqual(0, d.Fails[3]); int had = d.Coins; p.Finish(LevelBuilder.Build(20), 40, 5, 3, false); p.AddCoins(1000); Assert.GreaterOrEqual(d.Coins, had);
        }
        [Test] public void AWrongClockDoesNotLockTheDailyReward()
        { var p = New(); Assert.AreEqual(50, p.ClaimDaily(5000)); Assert.AreEqual(0, p.ClaimDaily(2000)); Assert.AreEqual(75, p.ClaimDaily(2001)); Assert.AreEqual(0, p.ClaimDaily(2000)); Assert.AreEqual(100, p.ClaimDaily(2002)); }
        [Test] public void AdsStartAfterLevel5AndThenEvery4()
        {
            var p = New(); var at = new List<int>(); for (int n = 1; n <= 20; n++) { p.Finish(LevelBuilder.Build(n), 1, 1, 1, false); if (p.AdDue(n)) { at.Add(n); p.AdShown(); } }
            Assert.AreEqual(new[] { 5, 9, 13, 17 }, at.ToArray()); p.Deliver(Progress.RemoveAdsId, "a"); p.Data.LevelsSinceAd = 99; Assert.IsFalse(p.AdDue(30));
        }
        [Test] public void APurchaseIsDeliveredOnce() { var p = New(); Assert.IsTrue(p.Deliver("coins_small", "o1")); Assert.IsFalse(p.Deliver("coins_small", "o1")); Assert.IsFalse(p.Deliver("coins_small", "")); Assert.IsFalse(p.Deliver("other", "o2")); Assert.AreEqual(1000, p.Data.Coins); }
        [Test] public void SkipOpensAfter4Falls() { var p = New(); for (int i = 0; i < 3; i++) p.Fell(1); Assert.IsFalse(p.Skip(1)); p.Fell(1); Assert.IsTrue(p.CanSkip(1)); Assert.IsTrue(p.Skip(1)); Assert.AreEqual(2, p.Data.Unlocked); Assert.AreEqual(0, p.Data.Stars[1]); Assert.IsFalse(p.CanSkip(1)); }
        [Test] public void AShieldHelpsAfter3Falls() { var p = New(); p.Fell(1); p.Fell(1); Assert.IsFalse(p.NeedsShield(1)); p.Fell(1); Assert.IsTrue(p.NeedsShield(1)); p.Finish(LevelBuilder.Build(1), 1, 1, 1, false); Assert.IsFalse(p.NeedsShield(1)); }
        [Test] public void DamagedSaveIsRepaired() { var d = new SaveData { Coins = -5, Unlocked = 999, Stars = new[] { 9 }, Balls = null, Ball = "nothing", Trails = null, Trail = null, Lanterns = null, DailyIndex = -3, Swipe = 0 }; d.Fix(); Assert.AreEqual(0, d.Coins); Assert.AreEqual(100, d.Unlocked); Assert.AreEqual(101, d.Stars.Length); Assert.AreEqual("classic", d.Ball); Assert.AreEqual("none", d.Trail); Assert.AreEqual(1f, d.Swipe); Assert.That(d.DailyIndex, Is.InRange(0, 6)); }
        /// <summary>Every price can be drawn with the letters of the game's font.</summary>
        [TestCase("$1.99", "USD", 1.99, "$1.99")]
        [TestCase("1,99\u00a0€", "EUR", 1.99, "1,99 €")]
        [TestCase("KES\u00a01,300.00", "KES", 1300, "KES 1,300.00")]
        [TestCase("₹\u00a089.00", "INR", 89, "INR 89")]
        [TestCase("\u200f١٢٫٥٠ د.إ.\u200f", "AED", 12.5, "AED 12.50")]
        [TestCase("₦3,200.00", "NGN", 3200, "NGN 3,200")]
        [TestCase("", "USD", 2, "USD 2")]
        [TestCase(null, null, 2, "")]
        public void PricesUseLettersOfTheFont(string local, string iso, double price, string want) => Assert.AreEqual(want, Progress.PriceText(local, iso, (decimal)price));
    }
}
