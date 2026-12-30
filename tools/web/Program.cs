using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using System.Text;
using BallGame.Core;

Console.WriteLine("ready");

public static partial class Api
{
    static LevelData lv = null!; static Sim sim = null!; static WorldMesh wm = null!; static CameraRig cam = new(); static AutoPilot? bot; static readonly List<Part> parts = new();
    static byte[] Pack(MeshData m)
    {
        var ms = new MemoryStream(); var w = new BinaryWriter(ms); w.Write(m.V.Count); w.Write(m.T.Count);
        foreach (var v in m.V) { w.Write(v.X); w.Write(v.Y); w.Write(v.Z); } foreach (var v in m.N) { w.Write(v.X); w.Write(v.Y); w.Write(v.Z); }
        foreach (var t in m.T) w.Write(t); foreach (var c in m.C) { w.Write((byte)(c >> 16)); w.Write((byte)(c >> 8)); w.Write((byte)c); }
        foreach (var u in m.U) { w.Write(u.X); w.Write(u.Y); } w.Write(m.A.ToArray()); return ms.ToArray();
    }
    static float clock;
    [JSExport] public static void Models(byte[] file) => ModelBank.Load(file);
    [JSExport] public static int ModelMesh() => (int)MeshId.Model;
    [JSExport] public static int ModelIndex(string name) => ModelBank.Index(name);
    [JSExport] public static string Load(int n)
    {
        lv = LevelBuilder.Build(n); race = null; sim = new Sim(lv); wm = new WorldMesh(lv); cam.Snap(true); bot = null; var t = Theme.For(lv); sim.Ground = wm.LandAt; sim.Water = wm.WaterAt; sim.PushOut = wm.PushOut; sim.Animal = wm.AnimalAt; var sb = new StringBuilder();
        sb.Append($"{{\"n\":{n},\"world\":{lv.World},\"name\":\"{t.Name}\",\"kind\":{(int)lv.Kind},\"boss\":\"{t.BossName}\",\"track\":{wm.Track.Count},\"scenery\":{wm.Scenery.Count},\"fog\":{t.Fog},\"fs\":{t.FogStart},\"fe\":{t.FogEnd},\"sun\":{t.SunLight},\"amb\":{t.Ambient},\"top\":{t.SkyTop},\"low\":{t.SkyLow},\"sy\":{t.SunYaw},\"sp\":{t.SunPitch},\"limit\":{lv.TimeLimit},\"title\":\"{lv.Title}\",\"say\":\"{lv.Say}\",\"goal\":{(int)lv.Goal},\"need\":{lv.Need},\"finish\":{lv.FinishS:0},\"key\":\"{t.Key}\",\"rain\":{(t.Rain ? 1 : 0)},\"flies\":{(t.Flies ? 1 : 0)},\"coins\":[");
        sb.Append(string.Join(",", lv.Coins.Select(c => FormattableString.Invariant($"{c.P.X:0.##},{c.P.Y:0.##},{c.P.Z:0.##}")))); sb.Append("],\"powers\":[");
        sb.Append(string.Join(",", lv.Powers.Select(c => FormattableString.Invariant($"{c.P.X:0.##},{c.P.Y:0.##},{c.P.Z:0.##},{(int)c.Kind}")))); sb.Append("],\"lantern\":[");
        if (lv.Lantern is Vector3 l) sb.Append(FormattableString.Invariant($"{l.X:0.##},{l.Y:0.##},{l.Z:0.##}")); sb.Append("]}"); return sb.ToString();
    }
    static Ghost? race; static float part;
    /// <summary>The kept best run of this level, as written by BestRun. An empty or old one shows nothing.</summary>
    [JSExport] public static void Race(byte[] file) => race = Ghost.Load(file, lv);
    /// <summary>The run just finished if it is the fastest, else nothing.</summary>
    [JSExport] public static byte[] BestRun() => sim.Rec?.Done is Ghost g && (race == null || g.Time < race.Time) ? g.Save() : new byte[0];
    /// <summary>Time of this run, time of the best run before it, near misses, seconds ahead at the last checkpoint (or 0 when unknown).</summary>
    [JSExport] public static double[] RunInfo() => new double[] { sim.Rec?.Done?.Time ?? 0, race?.Time ?? 0, sim.NearMisses, sim.Rec != null ? race?.Lead(sim.LastCheckpoint, sim.PlayTime) ?? 0 : 0, sim.FireCoins };
    /// <summary>Where the ghost ball is, or nothing.</summary>
    [JSExport] public static double[] GhostAt() { float t = sim.PlayTime - (1 - part) * Sim.Dt; if (race == null || sim.State != SimState.Rolling || t >= race.Time) return new double[0]; var p = race.At(t); return new double[] { p.X, p.Y, p.Z }; }
    [JSExport] public static byte[] TrackMesh(int i) => Pack(wm.Track[i]);
    [JSExport] public static byte[] SceneryMesh(int i) => Pack(wm.Scenery[i]);
    [JSExport] public static byte[] PartMesh(int id, int v) => Pack(Props.For((MeshId)id, v));
    [JSExport] public static byte[] NamedMesh(string k) => Pack(k switch { "coin" => Props.CoinMesh(), "p0" => Props.PowerMesh(PowerKind.Magnet), "p1" => Props.PowerMesh(PowerKind.Shield), "p2" => Props.PowerMesh(PowerKind.Boost), "lantern" => Props.LanternPiece(), _ when k.StartsWith("house") => Props.House(int.Parse(k[5..])), _ when k.StartsWith("tower") => Props.Tower(int.Parse(k[5..])), _ when k.StartsWith("map") => MapArt.Island(int.Parse(k[3..])), _ => WorldMesh.Backdrop(Theme.For(lv), lv.World) });
    [JSExport] public static byte[] BallTexture(int b, int w, int h) => Balls.Texture(b, w, h);
    [JSExport] public static byte[] BallExtra(int b) { var m = new MeshData(); Balls.All[b].Extra?.Invoke(m); return Pack(m); }
    [JSExport] public static string BallInfo() => string.Join(";", Balls.All.Select(b => b.Name + "," + b.Shine.ToString(System.Globalization.CultureInfo.InvariantCulture) + "," + b.Glow.ToString(System.Globalization.CultureInfo.InvariantCulture)));
    [JSExport] public static void Restart() { sim.Restart(); cam.Snap(); bot = null; }
    [JSExport] public static void Continue() { sim.Continue(); cam.Snap(); }
    /// <summary>Lets the test player run until a place or time, for pictures.</summary>
    [JSExport] public static void AutoTo(double s, double maxTime) { bot ??= new AutoPilot(sim, LevelBuilder.Build(lv.Number)); while (sim.Ball.S < s && sim.Time < maxTime && sim.State != SimState.Fell && sim.State != SimState.Won) { sim.Step(bot.Next()); if (((int)(sim.Time * 120) & 1) == 0) cam.Update(sim, sim.Ball.P, 1 / 60f); } }
    [JSExport] public static void Teleport(double s) { var f = lv.At((float)s); sim.Ball.P = f.At(0, .5f); sim.Ball.S = (float)s; for (int i = 0; i < 60; i++) { sim.State = SimState.Ready; sim.Step(default); } cam.Snap(); cam.Update(sim, sim.Ball.P, .016f); }
    [JSExport] public static string Obstacles() => string.Join(";", lv.Obstacles.Select(o => o.Kind + ":" + (int)o.S));
    [JSExport] public static byte[] Frame(double dt, double sx, double sy)
    {
        float k = sim.Advance((float)dt, new Vector2((float)sx, (float)sy)); part = k; var p = Vector3.Lerp(sim.PrevP, sim.Ball.P, k); cam.Update(sim, p, (float)dt);
        parts.Clear(); clock += (float)dt; Critters.Scene(sim, wm, clock, parts);
        var ms = new MemoryStream(); var w = new BinaryWriter(ms); void V(Vector3 v) { w.Write(v.X); w.Write(v.Y); w.Write(v.Z); }
        V(p); var spin = sim.SeenSpin; w.Write(spin.X); w.Write(spin.Y); w.Write(spin.Z); w.Write(spin.W); V(cam.Pos); V(cam.Look); w.Write(cam.Fov);
        var g = lv.At(sim.Ball.S); w.Write(sim.Ball.Grounded ? 1f : 0f); w.Write((float)sim.State); w.Write(sim.Progress); w.Write((float)sim.CoinsTaken); w.Write((float)lv.Coins.Count); w.Write((float)sim.Mult); w.Write(sim.TimeLeft); w.Write(sim.MagnetT); w.Write(sim.BoostT); w.Write(sim.Shield ? 1f : 0f); w.Write(sim.SeenTime); w.Write(sim.Ball.V.Length());
        w.Write((float)sim.Stars); w.Write(sim.GotLantern ? 1f : 0f); V(cam.UpDir); w.Write(sim.Gust); w.Write(M.Clamp01(sim.RivalS / lv.FinishS)); w.Write((float)sim.Why); w.Write(sim.SeenSize); w.Write((float)sim.Form); w.Write(sim.Heat); w.Write(sim.FireT); w.Write((float)sim.Combo); w.Write((float)sim.Events.Count); foreach (var e in sim.Events) { w.Write((float)e.Kind); w.Write(e.Amount); cam.On(e); } sim.Events.Clear();
        w.Write((float)parts.Count); foreach (var q in parts) { w.Write((float)q.Mesh); w.Write((float)q.Variant); V(q.P); w.Write(q.Q.X); w.Write(q.Q.Y); w.Write(q.Q.Z); w.Write(q.Q.W); V(q.Scale); w.Write(q.Solid ? 1f : 0f); }
        return ms.ToArray();
    }
    [JSExport] public static byte[] Gone() { var b = new byte[sim.CoinGone.Length + sim.PowerGone.Length]; for (int i = 0; i < sim.CoinGone.Length; i++) b[i] = sim.CoinGone[i] ? (byte)1 : (byte)0; for (int i = 0; i < sim.PowerGone.Length; i++) b[sim.CoinGone.Length + i] = sim.PowerGone[i] ? (byte)1 : (byte)0; return b; }
}
