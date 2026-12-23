using System.Collections.Concurrent;
using BallGame.Core;

/// <summary>Three kinds of players: how slowly they react, how often they decide, how far they look and how badly they aim.</summary>
public static class People
{
    public static readonly (string Name, int React, int Every, float Look, float Noise)[] Kinds = { ("new", 36, 42, 1.0f, 1.1f), ("normal", 26, 30, 1.2f, .75f), ("good", 18, 22, 1.4f, .4f) };
    public static float Boss = new Feel().BossPace;
    public static (SimState State, float Time, float S, string Where, int Hits, int Near) Play(int n, int kind, uint no, uint? seed = null, float extra = 0)
    {
        LevelData Mk() => seed is uint q ? LevelBuilder.Build(n, q, extra) : LevelBuilder.Build(n);
        var k = Kinds[kind]; var lv = Mk(); var s = new Sim(lv); s.Feel.BossPace = Boss; var bot = new AutoPilot(s, Mk()) { React = k.React, Every = k.Every, Look = k.Look, Noise = k.Noise, Seed = no * 31 + 7 }; int hits = 0;
        for (uint i = 0; i < no * 41; i++) s.Step(default);   // people do not all start at the same moment
        while (s.State is SimState.Ready or SimState.Rolling or SimState.Jumping && s.PlayTime < 90) { s.Step(bot.Next()); foreach (var e in s.Events) if (e.Kind == Ev.Hit) hits++; s.Events.Clear(); }
        string where = ""; if (s.State != SimState.Won) foreach (var o in lv.Obstacles) if (Math.Abs(o.S - s.Ball.S) < o.Reach) { where = o.Kind.ToString(); break; }
        if (s.State == SimState.Fell && where == "") where = s.Chase && s.Ball.S - s.BossS < 3 ? "caught" : "edge";
        return (s.State, s.PlayTime, s.Ball.S, where, hits, s.NearMisses);
    }
    public static void Curve(int tries, int first, int last)
    {
        var jobs = from n in Enumerable.Range(first, last - first + 1) from k in Enumerable.Range(0, 3) from t in Enumerable.Range(0, tries) select (n, k, t); var res = new ConcurrentBag<(int n, int k, bool won, float time, string where, float s, int hits, int near)>();
        Parallel.ForEach(jobs.OrderBy(j => j.t), j => { var r = Play(j.n, j.k, (uint)j.t + 8); bool ok = r.State == SimState.Won || (LevelBuilder.KindOf(j.n) == LevelKind.Bonus && r.State == SimState.TimeUp); res.Add((j.n, j.k, ok, r.Time, r.Where, r.S, r.Hits, r.Near)); });
        foreach (var g in res.GroupBy(r => r.n).OrderBy(g => g.Key))
        {
            var lv = LevelBuilder.Build(g.Key); string row = $"{g.Key,3} {lv.Kind,-6}"; for (int k = 0; k < 3; k++) row += $" {g.Count(r => r.k == k && r.won) * 100 / tries,4}%";
            var won = g.Where(r => r.k == 1 && r.won).ToList(); row += $"  {(won.Count > 0 ? lv.FinishS / won.Average(r => r.time) : 0),4:0.0}m/s {g.Where(r => r.k < 2).Average(r => r.won ? 1 : 0):0.00} aim {Aim(g.Key):0.00} near {g.Average(r => r.near):0.0} {(won.Count > 0 ? won.Average(r => r.time) : 0),5:0.0}s  " + string.Join(" ", g.Where(r => !r.won && r.k < 2).GroupBy(r => r.where).OrderByDescending(x => x.Count()).Take(4).Select(x => x.Key + "x" + x.Count())); Console.WriteLine(row);
        }
        for (int k = 0; k < 3; k++) Console.WriteLine(Kinds[k].Name + ": " + string.Join(" ", Enumerable.Range(0, 10).Select(d => res.Where(r => r.k == k && (r.n - 1) / 10 == d).ToList()).Where(l => l.Count > 0).Select(l => l.Count(r => r.won) * 100 / l.Count + "%")));
    }

    /// <summary>How often a new and a normal player together should win at the first go. Every world starts friendly and ends harder.</summary>
    public static float Aim(int n)
    {
        if (n <= 4) return 1; int w = LevelBuilder.WorldOf(n); float k = (LevelBuilder.IndexOf(n) - 1) / 19f; float[] a = { 1f, .88f, .83f, .78f, .72f }, b = { .82f, .73f, .67f, .61f, .55f }; return a[w] + (b[w] - a[w]) * k;
    }
    public static float Rate(int n, uint? seed, float extra, uint from, uint to)
    { int w = 0; for (int k = 0; k < 2; k++) for (uint t = from; t < to; t++) if (Play(n, k, t, seed, extra).State == SimState.Won) w++; return w / (2f * (to - from)); }
    /// <summary>Looks for a layout close to the aim for every level that is too easy or too hard. Prints seed and extra difficulty.</summary>
    public static void Tune(int first, int last)
    {
        Parallel.For(first, last + 1, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, n =>
        {
            if (LevelBuilder.KindOf(n) == LevelKind.Bonus) return; float aim = Aim(n), now = Rate(n, null, 0, 0, 8); if (Math.Abs(now - aim) <= .13f) { Console.WriteLine($"{n} keep {now:0.00} aim {aim:0.00}"); return; }
            LevelTuning.Seeds.TryGetValue(n, out uint s0); LevelTuning.Extra.TryGetValue(n, out float e0); float dir = now > aim ? 1 : -1, bestGap = Math.Abs(now - aim); string best = "none"; int tried = 0;
            foreach (float step in new[] { .08f, .16f, 0f, .24f }) for (uint q = 0; q < 5 && tried < 16; q++)
            {
                if (step == 0 && q == 0) continue; tried++; float e = e0 + dir * step; uint seed = s0 + q; var lv = LevelBuilder.Build(n, seed, e); var sim = new Sim(lv); var bot = new AutoPilot(sim, LevelBuilder.Build(n, seed, e));
                while (sim.State is SimState.Ready or SimState.Rolling or SimState.Jumping && sim.PlayTime < 40) { sim.Step(bot.Next()); sim.Events.Clear(); } if (sim.State != SimState.Won || (n > 4 && sim.PlayTime < 17) || lv.Coins.Count < 18 || sim.CoinsTaken < lv.Coins.Count * .55f) continue;
                float p = Rate(n, seed, e, 0, 4); if (Math.Abs(p - aim) > .26f) continue; p = (p + Rate(n, seed, e, 4, 8)) / 2; float gap = Math.Abs(p - aim); if (gap < bestGap) { bestGap = gap; best = $"{seed} {e:0.00} {p:0.00}"; } if (gap < .08f) goto done;
            }
            done: Console.WriteLine($"{n} was {now:0.00} aim {aim:0.00} -> {best}");
        });
    }
}
