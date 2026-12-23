using System.Collections.Concurrent;
using System.Diagnostics;
using BallGame.Core;

// Plays levels without a screen. Usage: bot [from] [to] [noise] [tries]
if (args.Length > 0 && args[0] == "find") { Find.Run(); return; }
// "weight" shows how many triangles each level draws at once, about 200 metres of it. Our own aim for cheap phones is under 150,000.
if (args.Length > 0 && args[0] == "weight")
{
    var all = Enumerable.Range(1, 100).AsParallel().Select(n => { var lv = LevelBuilder.Build(n); var w = new WorldMesh(lv); int track = w.Track.Sum(m => m.T.Count / 3), most = 0; for (int i = 0; i < w.Scenery.Count; i++) most = Math.Max(most, w.Scenery.Skip(i).Take(5).Sum(m => m.T.Count / 3)); return (n, track, most, sum: track + most, parts: w.Track.Count + w.Scenery.Count); }).OrderByDescending(x => x.sum).ToList();
    foreach (var x in all.Take(3).Append(all[^1])) Console.WriteLine($"level {x.n}: track {x.track}, scenery {x.most}, together {x.sum}, pieces {x.parts}"); Console.WriteLine($"middle level: {all[50].sum}"); return;
}
// "seeds 22 58" tries other layouts for hard levels: the robot must win, and the sloppy player should win 8 of 8.
if (args.Length > 1 && args[0] == "seeds")
{
    foreach (var a in args.Skip(1))
    {
        int n = int.Parse(a); var found = new ConcurrentBag<(uint Seed, int Wins, float Time, int Hits, string What)>();
        Parallel.For(1, 13, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, q =>
        {
            var r = Play.Run(n, 0, 60, (uint)q); if (r.State != SimState.Won || r.Time < 20 || r.Time > 38) return; int w = 0;
            for (uint t = 0; t < 8 && w + 8 - t >= 7; t++) if (Play.Run(n, 1.1f, 90, (uint)q, t + 5).State == SimState.Won) w++;
            found.Add(((uint)q, w, r.Time, r.Hits, string.Join(",", r.Level.Sections)));
        });
        foreach (var f in found.OrderByDescending(x => x.Wins).ThenBy(x => x.Seed).Take(3)) Console.WriteLine($"{n,3} seed {f.Seed} wins {f.Wins}/8 {f.Time:0.0}s {f.What}");
    }
    return;
}
// "curve [tries] [from] [to]" plays like people do: they see, wait a moment, and steer less exactly. Shows how often each kind of player wins a level at the first go.
if (args.Length > 0 && args[0] == "curve") { if (args.Length > 4) People.Boss = float.Parse(args[4]); People.Curve(args.Length > 1 ? int.Parse(args[1]) : 8, args.Length > 2 ? int.Parse(args[2]) : 1, args.Length > 3 ? int.Parse(args[3]) : 100); return; }
if (args.Length > 0 && args[0] == "where") { int n = int.Parse(args[1]), k = int.Parse(args[2]); foreach (var r in Enumerable.Range(0, 12).AsParallel().Select(t => People.Play(n, k, (uint)t))) Console.WriteLine(r); return; } // level kind: where each try ends
if (args.Length > 0 && args[0] == "rate") { foreach (var a in args.Skip(1).AsParallel().Select(a => { var p = a.Split(":"); return a + " " + People.Rate(int.Parse(p[0]), uint.Parse(p[1]), float.Parse(p[2]), 0, 12).ToString("0.00"); })) Console.WriteLine(a); return; } // level:seed:extra
if (args.Length > 0 && args[0] == "tune") { People.Tune(int.Parse(args[1]), int.Parse(args[2])); return; }
int from = args.Length > 0 ? int.Parse(args[0]) : 1, to = args.Length > 1 ? int.Parse(args[1]) : from;
float noise = args.Length > 2 ? float.Parse(args[2]) : 0; int tries = args.Length > 3 ? int.Parse(args[3]) : 1;
var rows = new ConcurrentDictionary<int, string>(); int ok = 0; var sw = Stopwatch.StartNew();
Parallel.For(from, to + 1, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, n =>
{
    string txt = ""; int w = 0; string died = "";
    for (int t = 0; t < tries; t++)
    {
        var res = Play.Run(n, noise, 90, null, (uint)t + 5);
        if (t == 0) txt = $"{n,3} {res.State,-8} {res.Time,5:0.0}s len {res.Level.FinishS,4} at {res.S,4:0} coins {res.Coins,2}/{res.Level.Coins.Count,2} x{res.Mult} hits {res.Hits,2} cps {res.Level.Checkpoints.Count} [{res.Where}] {string.Join(",", res.Level.Sections)}";
        if (res.State == SimState.Won) { Interlocked.Increment(ref ok); w++; } else died += res.Where + "@" + (int)res.S + "; ";
    }
    rows[n] = tries > 1 ? $"{n,3} {w}/{tries} {died}" : txt;
});
foreach (var k in rows.Keys.OrderBy(x => x)) Console.WriteLine(rows[k]);
Console.WriteLine($"won {ok}/{(to - from + 1) * tries} in {sw.Elapsed.TotalSeconds:0.0}s");

public record Result(SimState State, float Time, float S, int Coins, int Mult, int Hits, string Where, LevelData Level);
public static class Play
{
    public static Result Run(int n, float noise, float limit, uint? seed = null, uint seedNo = 5)
    {
        LevelData Mk() => seed is uint s ? LevelBuilder.Build(n, s) : LevelBuilder.Build(n);
        var lv = Mk(); var sim = new Sim(lv); var bot = new AutoPilot(sim, Mk()) { Noise = Math.Max(0, noise), Seed = seedNo }; int hits = 0;
        while (sim.State != SimState.Won && sim.State != SimState.Fell && sim.State != SimState.TimeUp && sim.Time < limit)
        { sim.Step(noise < 0 ? AutoPilot.Steer(sim, 0, 11f) : bot.Next()); foreach (var e in sim.Events) if (e.Kind == Ev.Hit) hits++; sim.Events.Clear(); }
        string where = ""; if (sim.State != SimState.Won) foreach (var o in lv.Obstacles) if (Math.Abs(o.S - sim.Ball.S) < o.Reach) where += o.Kind + " ";
        return new Result(sim.State, sim.PlayTime, sim.Ball.S, sim.CoinsTaken, sim.Mult, hits, where.Trim(), lv);
    }
}
