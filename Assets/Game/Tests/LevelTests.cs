using System.Collections.Generic;
using System.Numerics;
using BallGame.Core;
using NUnit.Framework;

namespace BallGame.Tests
{
    public class LevelTests
    {
        static IEnumerable<int> All() { for (int i = 1; i <= LevelBuilder.LevelCount; i++) yield return i; }

        [Test] public void EachWorldHas17Normal2Bonus1Boss()
        {
            for (int w = 0; w < 5; w++)
            {
                int n = 0, b = 0, x = 0; for (int i = 1; i <= 20; i++) { var k = LevelBuilder.KindOf(w * 20 + i); if (k == LevelKind.Normal) n++; else if (k == LevelKind.Bonus) b++; else x++; }
                Assert.AreEqual((17, 2, 1), (n, b, x)); Assert.AreEqual(LevelKind.Boss, LevelBuilder.KindOf(w * 20 + 20));
            }
        }
        [Test] public void SameNumberGivesSameLevel()
        {
            foreach (int n in new[] { 1, 37, 100 })
            {
                var a = LevelBuilder.Build(n); var b = LevelBuilder.Build(n); Assert.AreEqual(a.Guide.Count, b.Guide.Count); Assert.AreEqual(a.Coins.Count, b.Coins.Count);
                for (int i = 0; i < a.Guide.Count; i++) Assert.AreEqual(a.Guide[i].P, b.Guide[i].P); for (int i = 0; i < a.Obstacles.Count; i++) Assert.AreEqual(a.Obstacles[i].Phase, b.Obstacles[i].Phase);
            }
        }
        [Test] public void LevelsAreWellFormed([ValueSource(nameof(All))] int n)
        {
            var lv = LevelBuilder.Build(n);
            Assert.Greater(lv.Coins.Count, 15, "coins"); Assert.AreEqual(5, lv.Pads.Count); Assert.GreaterOrEqual(lv.Checkpoints.Count, 1);
            for (int i = 1; i < lv.Guide.Count; i++) { Assert.Less((lv.Guide[i].P - lv.Guide[i - 1].P).Length(), 2f, "jump in guide at " + i); Assert.Greater(lv.Guide[i].F.Z, 0.2f, "track turns back at " + i); }
            foreach (var c in lv.Checkpoints) { bool on = false; foreach (var b in lv.Ribbons) if (b.S0 <= c.S - 1 && b.S1 >= c.S + 1) on = true; Assert.IsTrue(on, "checkpoint over nothing at " + c.S); foreach (var o in lv.Obstacles) Assert.Greater(M.Abs(o.S - c.S), 3f, "checkpoint inside " + o.Kind); }
            foreach (var o in lv.Obstacles) Assert.GreaterOrEqual(n, LevelBuilder.FirstLevel[(int)o.Kind], o.Kind + " shows up too early");
            Assert.AreEqual(lv.IndexInWorld == LevelBuilder.LanternIndex[lv.World], lv.Lantern.HasValue, "lantern");
        }
        [Test] public void EveryObstacleAppearsWhenIntroduced()
        { for (int k = 0; k < LevelBuilder.FirstLevel.Length; k++) Assert.IsTrue(LevelBuilder.Build(LevelBuilder.FirstLevel[k]).Obstacles.Exists(o => (int)o.Kind == k), ((ObstacleKind)k).ToString()); }

        static void LoadModels([System.Runtime.CompilerServices.CallerFilePath] string here = "")
        { if (!ModelBank.Loaded) ModelBank.Load(System.IO.File.ReadAllBytes(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(here), "../Resources/Models/models.bytes"))); }

        [Test] public void AnimalsStayTogetherAndOnTheGround()
        {
            LoadModels(); var o = new List<Part>();
            foreach (Beast b in System.Enum.GetValues(typeof(Beast))) for (int i = 0; i < 60; i++) for (int run = 0; run < 3; run++)
            {
                o.Clear(); Critters.Pose(b, Vector3.Zero, Quaternion.Identity, 1, i * .17f, i * .09f, run, i % 2, .5f, o); float low = 9;
                foreach (var p in o)
                {
                    Assert.AreEqual(MeshId.Model, p.Mesh); Assert.GreaterOrEqual(p.Variant, 0, b + " has a missing part"); var m = ModelBank.Get(p.Variant); Assert.Greater(m.T.Count, 0);
                    foreach (var v in m.V) { var w = p.P + Vector3.Transform(v, p.Q); Assert.Less(w.Length(), 6.5f, b + " falls apart"); low = System.Math.Min(low, w.Y); }
                }
                if (b != Beast.Bird && b != Beast.Dolphin) { Assert.Greater(low, -.2f, b + " sinks"); Assert.Less(low, .35f, b + " floats"); }
            }
        }
        [Test] public void AnimalsKeepOffTheTrack()
        {
            LoadModels(); int seen = 0; var o = new List<Part>();
            for (int n = 1; n <= 100; n += n < 20 ? 1 : 4)
            {
                var lv = LevelBuilder.Build(n); var w = new WorldMesh(lv); foreach (var c in w.Animals) if (c.Habit == Habit.Graze || c.Habit == Habit.Wander) { seen++; foreach (var f in lv.Guide) { var d = f.P - c.Home; d.Y = 0; Assert.Greater(d.Length(), f.W + (c.Habit == Habit.Wander ? 3.4f : 1), $"level {n}: {c.Kind} on the track"); } }
                var s = new Sim(lv); o.Clear(); Critters.Scene(s, w, 3, o); foreach (var p in o) Assert.IsFalse(float.IsNaN(p.P.X + p.P.Y + p.P.Z + p.Q.W), "level " + n);
            }
            Assert.Greater(seen, 100);
        }
        [Test] public void CoinsNeverStandInEachOther()
        {
            for (int n = 1; n <= 100; n++) { var c = LevelBuilder.Build(n).Coins; for (int i = 0; i < c.Count; i++) for (int j = i + 1; j < c.Count; j++) Assert.Greater((c[i].P - c[j].P).Length(), .95f, "level " + n + " at " + c[i].S); }
        }
        [Test] public void SmashedPiecesFlyTheSameWayWhateverElseIsDrawn()
        {
            var o = LevelBuilder.Build(3).Obstacles.Find(x => x.Kind == ObstacleKind.Hammer); o.Break(1, Vector3.UnitZ * 12); var alone = new List<Part>(); var after = new List<Part> { new Part(MeshId.Pot, Vector3.Zero, Quaternion.Identity, Vector3.One) };
            o.Draw(1.5f, alone); o.Draw(1.5f, after); Assert.AreEqual(alone.Count + 1, after.Count); for (int i = 0; i < alone.Count; i++) Assert.Less((alone[i].P - after[i + 1].P).Length(), .001f);
        }
        [Test] public void WaitingAnimalsStartToJumpSoftly()
        {
            LoadModels(); var lv = LevelBuilder.Build(8); var w = new WorldMesh(lv); w.Animals.RemoveAll(c => c.Habit != Habit.Cheer || c.Started > 0); Assert.IsNotEmpty(w.Animals); var s = new Sim(lv); var bot = new AutoPilot(s, LevelBuilder.Build(8)); List<Part> a = new List<Part>(), b = new List<Part>(); float now = 0; int seen = 0, after = 0;
            for (int i = 0; i < 6000 && after < 120; i++)
            {
                s.Step(bot.Next()); s.Step(bot.Next()); (a, b) = (b, a); b.Clear(); Critters.Scene(s, w, now += 1 / 60f, b); if (s.State == SimState.Jumping || s.State == SimState.Won) after++; else if (s.State != SimState.Rolling) continue;
                if (after == 0) continue; var x = a.FindAll(p => p.Mesh == MeshId.Model); var y = b.FindAll(p => p.Mesh == MeshId.Model); if (x.Count != y.Count) continue;
                for (int k = 0; k < x.Count; k++) if (x[k].Variant % 1000 == y[k].Variant % 1000) { seen++; Assert.Less((x[k].P - y[k].P).Length(), .8f, $"part {k} at picture {i}, {after} after: {x[k].Variant} {x[k].P} {y[k].P}"); }
            }
            Assert.Greater(seen, 100);
        }
        [Test] public void AFallenBallBouncesOffACanyonWall()
        {
            LoadModels(); var lv = LevelBuilder.Build(9); var w = new WorldMesh(lv); var s = new Sim(lv) { Ground = w.LandAt, Water = w.WaterAt, PushOut = w.PushOut }; var r = new Rng(5); int falls = 0;
            for (int go = 0; go < 300; go++)
            {
                s.Restart(); float at = r.Range(10f, lv.FinishS - 20); var f = lv.At(at); float side = r.Sign(); s.State = SimState.Rolling; s.Ball.P = f.At(side * (f.W + .9f), 1); s.Ball.S = at; s.Ball.V = f.F * r.Range(5f, 24f) + f.R * (side * r.Range(3f, 12f)); var was = s.Ball.P; int fell = 0;
                for (int i = 0; i < 900 && fell < 360; i++)
                {
                    s.Step(Vector2.Zero); if (s.State == SimState.Fell) { fell++; Assert.Less((s.Ball.P - was).Length(), .6f, "try " + go + " at " + s.Ball.S); if (fell > 12) Assert.Less(w.LandAt(s.Ball.P.X, s.Ball.P.Z) - s.Ball.P.Y, .5f, "inside the ground, try " + go + " after " + fell); }
                    was = s.Ball.P;
                }
                if (fell > 300) falls++;
            }
            Assert.Greater(falls, 100);
        }
        [Test] public void ASpringThrowsTheBallThroughItsCoins()
        {
            foreach (int n in new[] { 4, 17 })
            {
                int rows = 0; var lv = LevelBuilder.Build(n); var s = new Sim(lv); var bot = new AutoPilot(s, LevelBuilder.Build(n));
                for (int i = 0; i < 120 * 90 && s.State != SimState.Won && s.State != SimState.Fell; i++) s.Step(bot.Next()); Assert.AreEqual(SimState.Won, s.State, "level " + n);
                foreach (var o in lv.Obstacles) if (o.Kind == ObstacleKind.Spring) { int all = 0, taken = 0; for (int i = 0; i < lv.Coins.Count; i++) if (lv.Coins[i].S > o.S && lv.Coins[i].S < o.S + 24) { all++; if (s.CoinGone[i]) taken++; } if (all == 0) continue; rows++; Assert.GreaterOrEqual(taken, all - 1, "level " + n + " spring at " + o.S); }
                Assert.Greater(rows, 0);
            }
        }
        [Test] public void TheHerdRunsAgainOnEveryTry()
        {
            LoadModels(); LevelData lv = null; WorldMesh w = null; Critter c = null; for (int n = 1; n <= 20 && c == null; n++) { lv = LevelBuilder.Build(n); w = new WorldMesh(lv); c = w.Animals.Find(a => a.Habit == Habit.Herd); } Assert.IsNotNull(c, "no herd in the savanna"); var o = new List<Part>(); var s = new Sim(lv); float now = 0;
            for (int go = 0; go < 3; go++)
            {
                s.Restart(); o.Clear(); Critters.Scene(s, w, now += 1, o); Assert.Less(c.Started, 0, "waits"); s.State = SimState.Rolling; s.Ball.P = c.Home - Vector3.UnitZ * 20; Critters.Scene(s, w, now += 1, o); Assert.Greater(c.Started, 0, "runs"); now += 30;
            }
        }
        /// <summary>Loose leaves are there twice, once for each side.</summary>
        static bool TwoSided(MeshData m, int i) { for (int j = i - 3; j <= i + 3; j += 6) if (j >= 0 && j < m.T.Count && m.T[j] == m.T[i] && m.T[j + 1] == m.T[i + 2] && m.T[j + 2] == m.T[i + 1]) return true; return false; }
        [Test] public void MeshesFaceOutwards()
        {
            LoadModels(); for (int i = 0; i < ModelBank.Count; i++) Assert.Greater(ModelBank.Get(i).T.Count, 0);
            var all = new List<MeshData>(); foreach (MeshId id in System.Enum.GetValues(typeof(MeshId))) all.Add(Props.For(id, 0)); all.Add(Props.CoinMesh()); all.Add(Props.FinishArch()); all.Add(Props.LanternPiece()); for (int i = 0; i < 3; i++) all.Add(Props.PowerMesh((PowerKind)i));
            for (int w = 0; w < 5; w++) { var m = new WorldMesh(LevelBuilder.Build(w * 20 + 3)); all.AddRange(m.Track); all.AddRange(m.Scenery); }
            int k = 0; foreach (var m in all)
            {
                Assert.Greater(m.T.Count, 0, "empty mesh " + k); int bad = 0, n = 0;
                for (int i = 0; i < m.T.Count; i += 3) { Vector3 a = m.V[m.T[i]], b = m.V[m.T[i + 1]], c = m.V[m.T[i + 2]], g = Vector3.Cross(b - a, c - a); if (g.LengthSquared() < 1e-10f) continue; n++; if (TwoSided(m, i)) continue; if (Vector3.Dot(g, m.N[m.T[i]] + m.N[m.T[i + 1]] + m.N[m.T[i + 2]]) < 0) bad++; }
                Assert.LessOrEqual(bad, n * 0.01f, $"mesh {k} has {bad} of {n} faces inside out"); k++;
            }
        }
    }
}
