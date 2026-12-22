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
        { for (int k = 0; k < 15; k++) Assert.IsTrue(LevelBuilder.Build(LevelBuilder.FirstLevel[k]).Obstacles.Exists(o => (int)o.Kind == k), ((ObstacleKind)k).ToString()); }

        [Test] public void MeshesFaceOutwards()
        {
            var all = new List<MeshData>(); foreach (MeshId id in System.Enum.GetValues(typeof(MeshId))) all.Add(Props.For(id, 0)); all.Add(Props.CoinMesh()); all.Add(Props.FinishArch()); all.Add(Props.LanternPiece()); for (int i = 0; i < 3; i++) all.Add(Props.PowerMesh((PowerKind)i));
            for (int w = 0; w < 5; w++) { var m = new WorldMesh(LevelBuilder.Build(w * 20 + 3)); all.AddRange(m.Track); all.AddRange(m.Scenery); }
            int k = 0; foreach (var m in all)
            {
                Assert.Greater(m.T.Count, 0, "empty mesh " + k); int bad = 0, n = 0;
                for (int i = 0; i < m.T.Count; i += 3) { Vector3 a = m.V[m.T[i]], b = m.V[m.T[i + 1]], c = m.V[m.T[i + 2]], g = Vector3.Cross(b - a, c - a); if (g.LengthSquared() < 1e-10f) continue; n++; if (Vector3.Dot(g, m.N[m.T[i]] + m.N[m.T[i + 1]] + m.N[m.T[i + 2]]) < 0) bad++; }
                Assert.LessOrEqual(bad, n * 0.01f, $"mesh {k} has {bad} of {n} faces inside out"); k++;
            }
        }
    }
}
