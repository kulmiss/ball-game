using System;
using System.Collections.Generic;

namespace BallGame.Core
{
    public sealed class TrailDef { public string Id = "", Name = ""; public int Price, ColorA, ColorB; }

    public struct LevelReward
    {
        public int Coins, WorldBonus, NearCoins, Stars; public bool FirstTime, OpenedWorld, FinishedGame;
        public int Total => Coins + WorldBonus + NearCoins;
        public List<string> NewBalls;
    }

    public enum Buy { Ok, NotEnoughCoins, AlreadyOwned, NotForSale }

    /// <summary>The rules for coins, stars, unlocking, the shop, daily rewards and when an ad may show.</summary>
    public sealed class Progress
    {
        public readonly SaveData Data;
        public readonly Missions Missions;
        public Progress(SaveData d) { Data = d.Fix(); Missions = new Missions(this); }

        public const int BonusCoinValue = 2, BossBonus = 80, WorldBonus = 300, SkipAfterFalls = 4;
        public const int FirstAdLevel = 5, LevelsPerAd = 4;
        public static readonly int[] Daily = { 50, 75, 100, 125, 150, 200, 300 };
        public static readonly TrailDef[] Trails =
        {
            new TrailDef { Id = "none", Name = "No trail" },
            new TrailDef { Id = "dust", Name = "Dust", Price = 300, ColorA = 0xF3D9A0, ColorB = 0xC99A5A }, new TrailDef { Id = "bubbles", Name = "Bubbles", Price = 400, ColorA = 0xBFF0FF, ColorB = 0x5AC0F0 },
            new TrailDef { Id = "petals", Name = "Petals", Price = 400, ColorA = 0xFF9AC0, ColorB = 0xF0457F }, new TrailDef { Id = "leaves", Name = "Leaves", Price = 450, ColorA = 0x9ADB5A, ColorB = 0x3F9A3A },
            new TrailDef { Id = "snow", Name = "Snow", Price = 500, ColorA = 0xFFFFFF, ColorB = 0xBFDDF8 }, new TrailDef { Id = "confetti", Name = "Confetti", Price = 500, ColorA = 0xFFC421, ColorB = 0xF0458A },
            new TrailDef { Id = "stars", Name = "Stars", Price = 550, ColorA = 0xFFF0A0, ColorB = 0xFFB31A }, new TrailDef { Id = "sparks", Name = "Sparks", Price = 550, ColorA = 0x7AF0F0, ColorB = 0x7448F2 },
            new TrailDef { Id = "fire", Name = "Fire", Price = 650, ColorA = 0xFFE45A, ColorB = 0xF0402A }, new TrailDef { Id = "rainbow", Name = "Rainbow", Price = 700, ColorA = 0xFF5A5A, ColorB = 0x5A7AFF },
        };

        public int TotalStars { get { int t = 0; for (int i = 1; i <= LevelBuilder.LevelCount; i++) if (LevelBuilder.KindOf(i) != LevelKind.Bonus) t += Data.Stars[i]; return t; } }
        public int WorldStars(int w) { int t = 0; for (int i = w * 20 + 1; i <= w * 20 + 20; i++) if (LevelBuilder.KindOf(i) != LevelKind.Bonus) t += Data.Stars[i]; return t; }
        public const int MaxWorldStars = 54;
        public bool CanPlay(int level) => level >= 1 && level <= Data.Unlocked;
        public bool WorldOpen(int w) => Data.Unlocked > w * 20;

        /// <summary>Coins for a finished run, before any doubling.</summary>
        public static int CoinsFor(LevelKind kind, int taken, int mult) => kind == LevelKind.Bonus ? taken * BonusCoinValue : kind == LevelKind.Boss ? taken * mult + BossBonus : taken * mult;

        public LevelReward Finish(LevelData lv, int coinsTaken, int mult, int stars, bool lantern, int nearMisses = 0, int fireCoins = 0)
        {
            var r = new LevelReward { NewBalls = new List<string>(), Stars = stars }; int n = lv.Number;
            r.Coins = CoinsFor(lv.Kind, coinsTaken + fireCoins, mult); r.NearCoins = nearMisses * Sim.CoinsPerNear; r.FirstTime = Data.Stars[n] == 0;
            Data.Stars[n] = Math.Max(Data.Stars[n], lv.Kind == LevelKind.Bonus ? 1 : Math.Max(1, stars)); Data.Fails[n] = 0;
            if (lv.Kind == LevelKind.Boss && !Data.WorldBonus[lv.World]) { Data.WorldBonus[lv.World] = true; r.WorldBonus = WorldBonus; r.OpenedWorld = lv.World < 4; r.FinishedGame = lv.World == 4; }
            if (lantern) { Data.Lanterns[lv.World] = true; }
            AddCoins(r.Total); Open(n + 1); Data.LevelsDone++; Data.LevelsSinceAd++; Award(r.NewBalls); return r;
        }
        void Open(int n) { if (n > Data.Unlocked && n <= LevelBuilder.LevelCount) Data.Unlocked = n; }
        public void AddCoins(int n) { if (n > 0) Data.Coins = (int)Math.Min(int.MaxValue / 2L, (long)Data.Coins + n); }

        public void Fell(int level) => Data.Fails[level]++;
        /// <summary>After three falls the next tries start with a shield.</summary>
        public bool NeedsShield(int level) => Data.Fails[level] >= 3;
        public bool CanSkip(int level) => Data.Fails[level] >= SkipAfterFalls && level < LevelBuilder.LevelCount && Data.Unlocked == level;
        /// <summary>Opens the next level without stars or coins.</summary>
        public bool Skip(int level) { if (!CanSkip(level)) return false; Data.Fails[level] = 0; Open(level + 1); return true; }

        // ---------- shop ----------
        public bool Owns(BallDef b) => Data.Balls.Contains(b.Id);
        public Buy BuyBall(int i)
        {
            var b = Core.Balls.All[i]; if (Owns(b)) return Buy.AlreadyOwned; if (b.Price <= 0) return Buy.NotForSale; if (Data.Coins < b.Price) return Buy.NotEnoughCoins;
            Data.Coins -= b.Price; Data.Balls.Add(b.Id); Data.Ball = b.Id; return Buy.Ok;
        }
        public bool UseBall(int i) { var b = Core.Balls.All[i]; if (!Owns(b)) return false; Data.Ball = b.Id; return true; }
        public Buy BuyTrail(int i)
        {
            var t = Trails[i]; if (Data.Trails.Contains(t.Id)) return Buy.AlreadyOwned; if (Data.Coins < t.Price) return Buy.NotEnoughCoins;
            Data.Coins -= t.Price; Data.Trails.Add(t.Id); Data.Trail = t.Id; return Buy.Ok;
        }
        public bool UseTrail(int i) { if (!Data.Trails.Contains(Trails[i].Id)) return false; Data.Trail = Trails[i].Id; return true; }

        static readonly (string Id, int Stars)[] StarBalls = { ("lion", 35), ("elephant", 100), ("rainbow", 200) };
        /// <summary>How far the player is towards an earned ball. False for balls without a number to reach.</summary>
        public bool Goal(string ball, out int have, out int need)
        {
            have = need = 0; if (ball == "goldlion") { need = 7; have = Math.Min(7, Data.DailyClaims); return true; }
            foreach (var g in StarBalls) if (g.Id == ball) { need = g.Stars; have = Math.Min(need, TotalStars); return true; } return false;
        }
        /// <summary>Gives every ball whose goal is reached. New ones are added to the list.</summary>
        public void Award(List<string> fresh)
        {
            void Give(string id, bool ok) { if (ok && !Data.Balls.Contains(id)) { Data.Balls.Add(id); fresh?.Add(id); } }
            int s = TotalStars; foreach (var g in StarBalls) Give(g.Id, s >= g.Stars); Give("goldlion", Data.DailyClaims >= 7);
            string[] l = { "sunset", "wave", "cloth", "neon", "ice" }; for (int i = 0; i < 5; i++) Give(l[i], Data.Lanterns[i]);
        }

        // ---------- daily reward ----------
        /// <summary>A day number in the player's own time zone.</summary>
        public static int DayOf(DateTime local) => (int)(local.Date - new DateTime(2020, 1, 1)).TotalDays + 1;
        /// <summary>True once per day. Setting the clock back does not give a second reward.</summary>
        public bool DailyReady(int today)
        {
            // Collected while the clock was set to a later date: count from today, or the reward would stay locked until then.
            if (Data.LastDaily > today + 1) Data.LastDaily = today; return Data.LastDaily == 0 || today > Data.LastDaily;
        }
        public int ClaimDaily(int today, List<string> fresh = null)
        {
            if (!DailyReady(today)) return 0; int c = Daily[Data.DailyIndex]; Data.LastDaily = today; Data.DailyIndex = (Data.DailyIndex + 1) % 7; Data.DailyClaims++; AddCoins(c); Award(fresh); return c;
        }

        /// <summary>When the next reminder comes: six in the evening of the next day, so never on a day the player was here.</summary>
        public static DateTime ReminderAt(DateTime now) => now.Date.AddDays(1).AddHours(18);

        // ---------- ads and purchases ----------
        /// <summary>Whether a full-screen ad may follow the score screen of the level just finished.</summary>
        public bool AdDue(int level) => !Data.NoAds && Data.LevelsDone >= FirstAdLevel && Data.LevelsSinceAd >= LevelsPerAd && level >= FirstAdLevel;
        public void AdShown() => Data.LevelsSinceAd = 0;
        public static readonly (string Id, int Coins)[] Packs = { ("coins_small", 1000), ("coins_medium", 3500), ("coins_large", 7000) };
        public const string RemoveAdsId = "remove_ads";
        /// <summary>
        /// The price from Google Play in letters that the game's font has. Most money signs are not in it, and they would show as empty boxes:
        /// then the short name of the money is used, such as INR 89.
        /// </summary>
        public static string PriceText(string local, string iso, decimal price)
        {
            var s = new System.Text.StringBuilder(); bool ok = !string.IsNullOrWhiteSpace(local);
            foreach (char c in local ?? "")
            {
                if (char.IsWhiteSpace(c)) { s.Append(' '); continue; } if (c == '\u200e' || c == '\u200f' || c == '\u061c') continue;   // marks for the direction of writing have no picture
                if ((c < ' ' || c > '~') && "€£¥ł".IndexOf(c) < 0) ok = false; s.Append(c);
            }
            if (ok || string.IsNullOrEmpty(iso)) return s.ToString().Trim();
            return iso + " " + price.ToString(price == decimal.Truncate(price) ? "#,0" : "#,0.00", System.Globalization.CultureInfo.InvariantCulture);
        }
        /// <summary>Hands out a purchase once. Returns false if this order was already handled or is unknown.</summary>
        public bool Deliver(string product, string order)
        {
            if (product == RemoveAdsId) { Data.NoAds = true; return true; }
            if (string.IsNullOrEmpty(order) || Data.Orders.Contains(order)) return false;
            foreach (var p in Packs) if (p.Id == product) { Data.Orders.Add(order); if (Data.Orders.Count > 200) Data.Orders.RemoveAt(0); AddCoins(p.Coins); return true; }
            return false;
        }
    }
}
