using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using BallGame.Core;
using NUnit.Framework;

namespace BallGame.Tests
{
    /// <summary>Near misses, the ghost ball and the daily missions.</summary>
    public class ExtrasTests
    {
        static Sim Play(int n, float noise = 0, uint seed = 5) { var s = new Sim(LevelBuilder.Build(n)); var bot = new AutoPilot(s, LevelBuilder.Build(n)) { Noise = noise, Seed = seed }; while (s.State is SimState.Ready || s.State is SimState.Rolling || s.State is SimState.Jumping) s.Step(bot.Next()); return s; }

        [Test] public void AnimalsDoNotWalkThroughHouses()
        {
            foreach (int n in new[] { 5, 41, 46, 47, 52, 57, 60, 83, 99 })
            {
                var w = new WorldMesh(LevelBuilder.Build(n)); var pts = new List<Vector3>(); foreach (var m in w.Scenery) for (int i = 0; i + 2 < m.T.Count; i += 3) pts.Add((m.V[m.T[i]] + m.V[m.T[i + 1]] + m.V[m.T[i + 2]]) / 3);
                foreach (var c in w.Animals)
                {
                    if (c.Habit != Habit.Wander) continue; var near = pts.FindAll(p => M.Abs(p.X - c.Home.X) < 5 && M.Abs(p.Z - c.Home.Z) < 5); int hits = 0;
                    for (int q = 0; q < 24; q++) { float a = q * M.PI / 12, x = c.Home.X + M.Cos(a) * 3.4f, z = c.Home.Z + M.Sin(a) * 3.4f, y = w.GroundAt(x, z); foreach (var p in near) if (p.Y > y + .7f && p.Y < y + 2 && new Vector2(p.X - x, p.Z - z).Length() < .5f) hits++; }
                    Assert.That(hits, Is.LessThan(25), $"{c.Kind} at {c.Home} of level {n}");   // a thin pole at the edge of its way does not matter
                }
            }
        }
        [Test] public void NothingStandsOnTheRoad()
        {
            foreach (int n in new[] { 6, 35, 46, 57, 61, 65, 72, 77, 92 })
            {
                var lv = LevelBuilder.Build(n); var pts = new List<Vector3>(); foreach (var m in new WorldMesh(lv).Scenery) for (int i = 0; i + 2 < m.T.Count; i += 3) pts.Add((m.V[m.T[i]] + m.V[m.T[i + 1]] + m.V[m.T[i + 2]]) / 3);
                foreach (var b in lv.Ribbons) for (int i = 0; i < b.Pts.Count; i++) { var f = b.Pts[i]; foreach (var p in pts) { if (M.Abs(p.Z - f.P.Z) > 4) continue; var d = p - f.P; float h = Vector3.Dot(d, f.U); if (M.Abs(Vector3.Dot(d, f.F)) < .6f && M.Abs(Vector3.Dot(d, f.R)) < f.W - .1f && h > .12f && h < 2.2f) Assert.Fail($"Something stands on the road at {b.S0 + i} of level {n}"); } }
            }
        }
        [Test] public void NothingStandsWhereObstaclesMove()
        {
            foreach (int n in new[] { 55, 60, 62, 64, 68, 72, 76, 77 })
            {
                var lv = LevelBuilder.Build(n); var pts = new List<Vector3>(); foreach (var m in new WorldMesh(lv).Scenery) for (int i = 0; i + 2 < m.T.Count; i += 3) pts.Add((m.V[m.T[i]] + m.V[m.T[i + 1]] + m.V[m.T[i + 2]]) / 3);
                foreach (var o in lv.Obstacles)
                {
                    if (!(o is Crossing) && o.Kind != ObstacleKind.Pusher && o.Kind != ObstacleKind.Hammer) continue; var near = pts.FindAll(p => (p - o.F.P).Length() < 18 && Vector3.Dot(p - o.F.P, o.F.U) > 0); var ball = new Ball { P = o.F.P - o.F.F * 30 };
                    for (float t = 0; t < 6; t += .1f)
                    {
                        o.Step(t, .1f, ball); foreach (var q in o.Shapes) if (q.On && q.Touch != Touch.Floor) foreach (var p in near) Assert.That(q.Hit(p, .02f, out _, out var deep, out _) && deep > .12f, Is.False, $"{o.Kind} at {o.S:0} of level {n}");
                    }
                }
            }
        }
        [Test] public void GhostFollowsTheRunAndSurvivesTheFile()
        {
            foreach (int n in new[] { 1, 47, 80 })
            {
                var s = new Sim(LevelBuilder.Build(n)); var bot = new AutoPilot(s, LevelBuilder.Build(n)); var path = new System.Collections.Generic.List<(float T, Vector3 P)>();
                while (s.State is SimState.Ready || s.State is SimState.Rolling || s.State is SimState.Jumping) { s.Step(bot.Next()); if (s.State == SimState.Rolling) path.Add((s.PlayTime, s.Ball.P)); }
                Assert.AreEqual(SimState.Won, s.State); var g = s.Rec.Done; Assert.IsNotNull(g); var file = g.Save(); Assert.Less(file.Length, 6000); var h = Ghost.Load(file, s.Level); Assert.IsNotNull(h); Assert.AreEqual(g.Time, h.Time); Assert.AreEqual(g.Splits, h.Splits); Assert.AreEqual(s.Level.Checkpoints.Count - 1, h.Splits.Count);
                foreach (var (t, p) in path.Where((x, i) => i % 7 == 0 && x.T > .1f && x.T < g.Time - .1f)) Assert.Less((h.At(t) - p).Length(), .35f, $"level {n} at {t:0.0}");
                Assert.IsNull(Ghost.Load(file, LevelBuilder.Build(n + 1)), "another level"); Assert.IsNull(Ghost.Load(file.Take(file.Length / 2).ToArray(), s.Level), "damaged"); Assert.IsNull(Ghost.Load(new byte[20], s.Level)); Assert.IsNull(Ghost.Load(null, s.Level));
                Assert.AreEqual(1.5f, h.Lead(1, h.Splits[0] - 1.5f).Value, .01f); Assert.IsNull(h.Lead(99, 1)); Assert.IsNull(h.Lead(0, 1));
            }
        }
        [Test] public void OnlyARunInOneGoCanBeRaced()
        {
            var s = new Sim(LevelBuilder.Build(1)); s.Step(new Vector2(0, .1f)); for (int i = 0; i < 300; i++) s.Step(Vector2.Zero); s.Continue(); var bot = new AutoPilot(s, LevelBuilder.Build(1)); while (s.State != SimState.Won && s.Time < 90) s.Step(bot.Next()); Assert.AreEqual(SimState.Won, s.State); Assert.IsNull(s.Rec);
            s.Restart(); Assert.IsNotNull(s.Rec); Assert.IsNull(new Sim(LevelBuilder.Build(9)).Rec, "bonus levels have no race");
        }
        [Test] public void PassingCloseCountsOnceAndATouchNever()
        {
            var lv = LevelBuilder.Build(3); int i = lv.Obstacles.FindIndex(o => o.Kind == ObstacleKind.Hammer); int near = 0, hit = 0, far = 0;
            for (int start = 0; start < 60; start++)
            {
                var s = new Sim(LevelBuilder.Build(3)); var o = s.Level.Obstacles[i]; for (int k = 0; k < start * 6; k++) s.Step(Vector2.Zero); var f = s.Level.At(o.S - 7); s.Ball.P = f.At(0, Sim.R); s.Ball.S = o.S - 7; s.Ball.V = f.F * 12; bool touched = false; int events = 0;
                while (s.Ball.S < o.S + 7 && s.State != SimState.Fell && s.Time < 20) { s.Step(new Vector2(0, .001f)); foreach (var e in s.Events) { if (e.Kind == Ev.Hit) touched = true; if (e.Kind == Ev.Near) events++; } s.Events.Clear(); }
                Assert.LessOrEqual(s.NearMisses, 1); Assert.AreEqual(s.NearMisses, events); if (touched) { hit++; Assert.AreEqual(0, s.NearMisses); } else if (s.NearMisses == 1) near++; else far++;
            }
            Assert.Greater(near, 0); Assert.Greater(hit, 0); Assert.Greater(far, 0);
        }
        [Test] public void NearMissesPayAndAreNotDoubledByTheJump() { var p = new Progress(new SaveData()); var r = p.Finish(LevelBuilder.Build(3), 10, 3, 1, false, 4); Assert.AreEqual((30, 20, 50), (r.Coins, r.NearCoins, r.Total)); Assert.AreEqual(50, p.Data.Coins); }

        [Test] public void EveryDayHasThreeDifferentMissionsThatCanBeDone()
        {
            var seen = new System.Collections.Generic.HashSet<int>();
            for (int day = 2500; day < 2600; day++) foreach (int open in new[] { 1, 50 })
            {
                var p = new Progress(new SaveData { Unlocked = open }); p.Missions.Refresh(day); var k = p.Data.MissionKind; Assert.AreEqual(3, k.Distinct().Count()); foreach (var x in k) { seen.Add(x); if (open == 1) Assert.IsFalse(x == (int)MissionKind.Near || x == (int)MissionKind.Powers); }
                var same = new Progress(new SaveData { Unlocked = open }); same.Missions.Refresh(day); Assert.AreEqual(k, same.Data.MissionKind); for (int i = 0; i < 3; i++) { Assert.Greater(p.Data.MissionNeed[i], 0); Assert.IsNotEmpty(p.Missions.Text(i)); }
            }
            Assert.AreEqual(7, seen.Count);
        }
        [Test] public void MissionsPayOnceAndAllThreeGiveABonus()
        {
            var p = new Progress(new SaveData { Unlocked = 50 }); var m = p.Missions; m.Refresh(3000); Assert.AreEqual(0, m.Collect(0)); int done = 0; for (int i = 0; i < 12; i++) done += m.Add(3000, new RunCount { Coins = 30, Near = 2, Powers = 1, Stars = 3, Mult = 3, Won = true }).Count;
            Assert.AreEqual(3, done); Assert.IsTrue(m.AnyToCollect); Assert.AreEqual(25 + 35 + 50 + 40, m.Collect(2) + m.Collect(0) + m.Collect(1)); Assert.AreEqual(0, m.Collect(1)); Assert.AreEqual(150, p.Data.Coins); Assert.IsFalse(m.AnyToCollect);
            m.Refresh(2999); Assert.IsTrue(p.Data.MissionBonus, "the clock went back a day"); m.Refresh(3001); Assert.IsFalse(p.Data.MissionBonus); Assert.AreEqual(0, m.Have(0));
        }
        [Test] public void AFinishedMissionIsPaidWhenTheDayEnds() { var p = new Progress(new SaveData()); p.Missions.Refresh(3000); p.Data.MissionHave[1] = p.Data.MissionNeed[1]; p.Missions.Refresh(3001); Assert.AreEqual(35, p.Data.Coins); }
        [Test] public void ARunIsNotCountedTwiceAfterAContinue()
        {
            var s = new Sim(LevelBuilder.Build(1)); var c = new RunCounter(); s.CoinsTaken = 7; s.NearMisses = 1; var a = c.Take(s, false); Assert.AreEqual((7, 1, false), (a.Coins, a.Near, a.Won)); s.CoinsTaken = 10; a = c.Take(s, true); Assert.AreEqual((3, 0, true), (a.Coins, a.Near, a.Won)); c.Clear(); Assert.AreEqual(10, c.Take(s, true).Coins);
        }
        [Test] public void ADamagedGhostFileIsNeverShown()
        {
            var s = Play(1); var file = s.Rec.Done.Save(); var r = new Rng(3); int kept = 0;
            for (int i = 0; i < 3000; i++)
            {
                var d = (byte[])file.Clone(); for (int k = r.Range(1, 5); k > 0; k--) d[r.Range(0, d.Length)] = (byte)r.Range(0, 256); if (i % 3 == 0) System.Array.Resize(ref d, r.Range(0, d.Length));
                var g = Ghost.Load(d, s.Level); if (g == null) continue; kept++; for (float t = 0; t < g.Time + 1; t += .25f) { var p = g.At(t); Assert.IsFalse(float.IsNaN(p.X + p.Y + p.Z)); Assert.Less(p.Length(), 2e5f); }
            }
            Assert.Greater(kept, 0); var nan = (byte[])file.Clone(); System.BitConverter.GetBytes(float.NaN).CopyTo(nan, 12 + nan[9] * 4); Assert.IsNull(Ghost.Load(nan, s.Level));
        }
        [Test] public void DamagedMissionsAreMadeAgain()
        {
            var d = new SaveData { MissionDay = 3000, MissionNeed = new[] { 0, 5, 5 }, MissionKind = new[] { 0, 1, 2 } }; var p = new Progress(d); Assert.AreEqual(0, d.MissionDay); Assert.IsFalse(p.Missions.AnyToCollect); p.Missions.Refresh(3000); Assert.AreEqual(0, d.Coins); Assert.Greater(d.MissionNeed[0], 0);
            d = new SaveData { MissionDay = 3000, MissionNeed = new[] { 5, 5, 5 }, MissionKind = new[] { 0, 99, 2 } }; d.Fix(); Assert.AreEqual(0, d.MissionDay);
        }
        [Test] public void OldSavesGetMissions() { var d = new SaveData { MissionKind = null, MissionPaid = new bool[1], MissionDay = 9 }; d.Fix(); var p = new Progress(d); p.Missions.Refresh(3000); Assert.AreEqual(3000, d.MissionDay); Assert.AreEqual(3, d.MissionPaid.Length); }
    }
}
