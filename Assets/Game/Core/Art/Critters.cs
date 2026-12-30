using System;
using System.Collections.Generic;
using System.Numerics;

namespace BallGame.Core
{
    public enum Beast { Elephant, Giraffe, Zebra, Rhino, Bird, Camel, Monkey, Gorilla, Flamingo, Dolphin }
    public enum Habit { Graze, Wander, Herd, Fly, Cheer, Float, Leap, Drive }

    /// <summary>An animal beside the track. It moves by turning its body parts around their joints.</summary>
    public sealed class Critter
    {
        public Beast Kind; public Habit Habit; public Vector3 Home; public float Yaw, Scale = 1, Phase, Side = 1;
        /// <summary>For a herd: when it started to run, or below zero while it waits.</summary>
        public float Started = -1;
        /// <summary>When a waiting animal began to jump for joy.</summary>
        public float JoyAt = -1;
    }

    /// <summary>Joints and movements of the animals.</summary>
    public static class Critters
    {
        /// <summary>How far away animals are still drawn. Slow phones use less than 1.</summary>
        public static float Reach = 1;
        /// <summary>True in the shop, where a waving animal would stand behind the buttons.</summary>
        public static bool HideGreeters;
        /// <summary>From this distance on, animals use their light models.</summary>
        public const float FarAt = 38; static Vector3 _eye;
        struct Bone { public int Mesh, Parent; public Vector3 Pivot; public char Job; public float Beat; }
        static readonly Dictionary<Beast, Bone[]> Rigs = new Dictionary<Beast, Bone[]>(); static int _bank = -1;
        static readonly Quaternion[] _q = new Quaternion[16]; static readonly Vector3[] _p = new Vector3[16];

        static Bone B(string mesh, float x, float y, float z, char job, float beat = 0, int parent = -1) => new Bone { Mesh = ModelBank.Index(mesh), Pivot = new Vector3(x, y, z), Job = job, Beat = beat, Parent = parent };
        // Jobs: b body, l leg, n neck, h head, t tail, e ear (beat is the side), k trunk, w wing.
        static Bone[] Rig(Beast k)
        {
            if (_bank != ModelBank.Count) { Rigs.Clear(); _bank = ModelBank.Count; }
            if (Rigs.TryGetValue(k, out var r)) return r;
            switch (k)
            {
                case Beast.Elephant: r = new[] { B("ele_body", 0, 1.6f, 0, 'b'), B("ele_fl", 0, 1.35f, .62f, 'l', 0), B("ele_fr", 0, 1.35f, .62f, 'l', .5f), B("ele_bl", 0, 1.35f, -.88f, 'l', .75f), B("ele_br", 0, 1.35f, -.88f, 'l', .25f), B("ele_head", 0, 2.1f, .9f, 'h', 0, 0), B("ele_trunk", 0, 2.02f, 1.7f, 'k', 0, 5), B("ele_earl", -.52f, 2.3f, 1f, 'e', -1, 5), B("ele_earr", .52f, 2.3f, 1f, 'e', 1, 5), B("ele_tail", 0, 1.85f, -1.42f, 't', 0, 0) }; break;
                case Beast.Giraffe: r = new[] { B("gir_body", 0, 1.95f, 0, 'b'), B("gir_fl", 0, 1.8f, .48f, 'l', 0), B("gir_fr", 0, 1.8f, .48f, 'l', .5f), B("gir_bl", 0, 1.8f, -.78f, 'l', .75f), B("gir_br", 0, 1.8f, -.78f, 'l', .25f), B("gir_neck", 0, 2.2f, .55f, 'n', 0, 0), B("gir_head", 0, 4.02f, 1.08f, 'h', 0, 5), B("gir_tail", 0, 2.1f, -1.1f, 't', 0, 0) }; break;
                case Beast.Zebra: r = new[] { B("zeb_body", 0, 1.18f, 0, 'b'), B("zeb_fl", 0, 1.05f, .46f, 'l', 0), B("zeb_fr", 0, 1.05f, .46f, 'l', .5f), B("zeb_bl", 0, 1.05f, -.62f, 'l', .75f), B("zeb_br", 0, 1.05f, -.62f, 'l', .25f), B("zeb_head", 0, 1.35f, .55f, 'n', 0, 0), B("zeb_tail", 0, 1.35f, -.9f, 't', 0, 0) }; break;
                case Beast.Rhino: r = new[] { B("rhi_body", 0, 1.35f, 0, 'b'), B("rhi_fl", 0, 1.05f, .66f, 'l', 0), B("rhi_fr", 0, 1.05f, .66f, 'l', .5f), B("rhi_bl", 0, 1.05f, -.86f, 'l', .75f), B("rhi_br", 0, 1.05f, -.86f, 'l', .25f), B("rhi_head", 0, 1.5f, .95f, 'h', 0, 0), B("rhi_tail", 0, 1.55f, -1.38f, 't', 0, 0) }; break;
                case Beast.Camel: r = new[] { B("cam_body", 0, 1.75f, 0, 'b'), B("cam_fl", 0, 1.65f, .52f, 'l', 0), B("cam_fr", 0, 1.65f, .52f, 'l', .5f), B("cam_bl", 0, 1.65f, -.82f, 'l', .75f), B("cam_br", 0, 1.65f, -.82f, 'l', .25f), B("cam_neck", 0, 1.9f, .65f, 'n', 0, 0), B("cam_head", 0, 2.85f, 1.55f, 'h', 0, 5), B("cam_tail", 0, 1.9f, -1.15f, 't', 0, 0) }; break;
                case Beast.Monkey: r = new[] { B("mon_body", 0, .6f, 0, 'b'), B("mon_head", 0, 1.32f, 0, 'h', 0, 0), B("mon_arml", -.38f, 1.2f, 0, 'a', -1, 0), B("mon_armr", .38f, 1.2f, 0, 'a', 1, 0), B("mon_bl", 0, .55f, 0, 'l', 0), B("mon_br", 0, .55f, 0, 'l', .5f), B("mon_tail", 0, .6f, -.3f, 't', 0, 0) }; break;
                case Beast.Gorilla: r = new[] { B("gor_body", 0, .6f, 0, 'b'), B("gor_head", 0, 1.32f, .05f, 'h', 0, 0), B("gor_arml", -.65f, 1.2f, 0, 'a', -1, 0), B("gor_armr", .65f, 1.2f, 0, 'a', 1, 0), B("gor_bl", 0, .55f, 0, 'l', 0), B("gor_br", 0, .55f, 0, 'l', .5f) }; break;
                case Beast.Flamingo: r = new[] { B("fla_body", 0, 1.3f, 0, 'b'), B("fla_bl", 0, 1.15f, 0, 'l', 0), B("fla_br", 0, 1.15f, 0, 'l', .5f), B("fla_neck", 0, 1.42f, .36f, 'n', 0, 0) }; break;
                case Beast.Dolphin: r = new[] { B("dol_body", 0, 0, 0, 'b'), B("dol_tail", 0, 0, -.7f, 'f', 0, 0) }; break;
                default: r = new[] { B("bir_body", 0, 0, 0, 'b'), B("bir_wingl", -.09f, .02f, 0, 'w', -1, 0), B("bir_wingr", .09f, .02f, 0, 'w', 1, 0) }; break;
            }
            return Rigs[k] = r;
        }

        /// <summary>Adds the parts of one animal. gait counts steps, run is 0 for standing, 1 for walking and 2 for galloping, eat is 0 to 1, look is how far the head turns.</summary>
        public static void Pose(Beast k, Vector3 at, Quaternion rot, float scale, float time, float gait, float run, float eat, float look, List<Part> o)
        {
            var rig = Rig(k); float g = gait * 2 * M.PI, stride = M.Lerp(0, .42f, M.Clamp01(run)) + .38f * M.Clamp01(run - 1), hop = run > 1 ? M.Abs(M.Sin(g * .5f)) * .16f : M.Sin(g * 2) * .025f * run;
            float LegTurn(float beat) => M.Sin(g + (run > 1 ? (beat == 0 ? 0 : beat == .5f ? .12f : beat == .75f ? .5f : .62f) : beat) * 2 * M.PI) * stride;
            // The body comes down as far as the straightest leg allows, so that a foot always stands on the ground.
            float drop = 9; foreach (var b in rig) if (b.Job == 'l') drop = Math.Min(drop, b.Pivot.Y * (1 - M.Cos(LegTurn(b.Beat)))); if (drop < 9) hop -= drop;
            for (int i = 0; i < rig.Length; i++)
            {
                var b = rig[i]; float x = 0, y = 0, z = 0;
                switch (b.Job)
                {
                    case 'b': x = run > 1 ? M.Sin(g) * .10f : M.Sin(time * 1.1f) * .008f; z = M.Sin(g) * .025f * M.Clamp01(run) * (run > 1 ? 0 : 1); break;
                    case 'l': x = LegTurn(b.Beat); break;
                    case 'n': x = eat * (k == Beast.Zebra ? 1.45f : k == Beast.Flamingo ? 1.2f : .5f) + M.Sin(g * 2) * .05f * M.Clamp01(run) + M.Sin(time * .8f) * .03f; y = look * .5f; z = M.Sin(time * .5f) * .02f; break;
                    case 'h': x = (k == Beast.Giraffe ? -eat * .2f : eat * .22f) + M.Sin(time * 1.3f) * .035f - (run > 1 ? .12f * M.Sin(g + 1) : 0); y = look * .55f; z = M.Sin(time * .7f) * .04f; break;
                    case 'k': x = -.10f + M.Sin(time * 1.4f) * .16f - eat * .35f; z = M.Sin(time * .9f + 1) * .14f; break;
                    case 'e': { float f = M.Sin(time * 2.2f) * .5f + .5f; y = b.Beat * (.15f + f * f * .55f); break; }
                    case 't': x = .12f + M.Clamp01(run - 1) * .9f; z = M.Sin(time * 3.1f) * .35f; break;
                    case 'a': { float up = M.Smooth(-eat / .35f); x = M.Lerp(M.Sin(time * 1.6f + b.Beat * 1.6f) * .18f - M.Sin(g) * b.Beat * stride, -2.5f + M.Sin(time * 5 + b.Beat) * .45f, up); z = b.Beat * M.Lerp(.1f, .35f, up); break; }
                    case 'f': x = M.Sin(time * 9) * .35f; break;
                    case 'w': z = b.Beat * (.15f + M.Sin(g) * .75f); break;
                }
                var q = Quaternion.CreateFromYawPitchRoll(y, x, z); Vector3 p = b.Pivot - Vector3.Transform(b.Pivot, q);
                if (b.Job == 'b') p.Y += hop; else if (b.Job == 'l') { p.Y += hop + Math.Max(0, M.Cos(g + b.Beat * 2 * M.PI)) * .06f * M.Clamp01(run); }
                if (b.Parent >= 0) { p = _p[b.Parent] + Vector3.Transform(p, _q[b.Parent]); q = M.Then(q, _q[b.Parent]); }
                _q[i] = q; _p[i] = p; o.Add(new Part(MeshId.Model, at + Vector3.Transform(p * scale, rot), M.Then(q, rot), new Vector3(scale, scale, scale), Vector3.DistanceSquared(at, _eye) > FarAt * FarAt ? b.Mesh + ModelBank.FarStart : b.Mesh));
            }
        }

        static void Keep(int first, List<Part> o) { for (int i = first; i < o.Count; i++) { var p = o[i]; p.Solid = true; o[i] = p; } }
        /// <summary>The magic gates and the basket under the balloon.</summary>
        static void Magic(Sim s, float time, List<Part> o)
        {
            foreach (var z in s.Level.Zones) for (int e = 0; e < 2; e++)
            {
                float at = e == 0 ? z.A : z.B; if (at < s.Ball.S - 12 || at > s.Ball.S + (Reach < 1 ? 130 : 170)) continue; int f = e == 0 ? (int)z.Form : 0; var g = s.Level.At(at); float k = (g.W + .95f) / 3.88f; var p = g.At(0, Props.GateUp * k); var q = g.Rot; var size = Vector3.One * k;
                o.Add(new Part(MeshId.MagicGate, p, M.Then(M.AxisAngle(Vector3.UnitZ, time * .35f), q), size, f)); o.Add(new Part(MeshId.MagicGate, p + g.U * (.12f * M.Sin(time * 2.6f)), q, size, f + 4)); o.Add(new Part(MeshId.MagicGate, p, M.Then(M.AxisAngle(Vector3.UnitZ, -time * 1.7f), q), size * (1 + .05f * M.Sin(time * 4)), f + 8));
            }
            var v = s.Ball.V; int n = o.Count;
            if ((s.Form == Form.Balloon || (s.Before == Form.Balloon && s.Form != Form.Giant)) && s.State != SimState.Fell) { var r = s.Level.At(s.Ball.S); float lean = M.Clamp(Vector3.Dot(v, r.R) * .05f, -.4f, .4f), open = M.Clamp01((s.SeenSize - Sim.R) / .3f); if (open > .02f) o.Add(new Part(MeshId.Basket, s.SeenP, M.Then(M.AxisAngle(Vector3.UnitZ, lean), r.Rot), Vector3.One * (s.SeenSize * open))); }
            Keep(n, o);
        }
        /// <summary>Far animals grow over the last metres before they are seen in full, so that none of them pops up.</summary>
        static float Grown(float left) => .02f + .98f * M.Smooth(left / 12);
        /// <summary>Everything that moves in the scene: obstacles, boss and animals. time keeps going while the game waits.</summary>
        public static void Scene(Sim s, WorldMesh w, float time, List<Part> o)
        {
            foreach (var b in s.Level.Obstacles) if (b.S > s.Ball.S - (b.Kind == ObstacleKind.Pots ? 60 : 25) && b.S < s.Ball.S + (Reach < 1 ? 130 : 170)) b.Draw(s.SeenTime, o);
            Magic(s, time, o);
            int first = o.Count; s.BossParts(o); Keep(first, o); _eye = s.Ball.P;
            if (!ModelBank.Loaded) return;
            // Swap the simple animals for the sculpted, moving ones.
            int n = o.Count; for (int i = 0; i < n; i++)
            {
                var p = o[i]; if (p.Mesh != MeshId.Zebra && p.Mesh != MeshId.Rhino) continue; bool boss = p.Mesh == MeshId.Rhino; p.Mesh = MeshId.Model; float size = p.Scale.X; p.Scale = Vector3.Zero; p.Variant = 0; o[i] = p;
                if (boss) { first = o.Count; Pose(Beast.Rhino, p.P, p.Q, 1.55f, time, s.SeenTime * 2.6f, s.BossOn ? 2 : 0, s.BossOn ? .3f : 0, 0, o); Keep(first, o); } else Pose(Beast.Zebra, p.P, p.Q, size, time + p.P.X, s.SeenTime * 1.9f + i * .3f, 1.6f, 0, 0, o);
            }
            var ball = s.Ball.P;
            foreach (var c in w.Animals)
            {
                float dz = c.Home.Z - ball.Z; if (c.Habit == Habit.Float)
                {
                    float end = c.Kind == Beast.Bird ? 210 : 120; if (dz > -40 && dz < end) o.Add(new Part(MeshId.Balloon, c.Home + new Vector3(M.Sin(time * .13f + c.Phase * 9) * 3, M.Sin(time * .4f + c.Phase * 7) * 1.2f, 0), M.Then(M.AxisAngle(Vector3.UnitZ, .04f * M.Sin(time * .5f + c.Phase * 5)), M.AxisAngle(Vector3.UnitY, time * .1f + c.Phase * 6)), Vector3.One * (c.Scale * Grown(end - dz)), ((int)(c.Phase * 40) & 3) + (int)c.Started + 1)); continue;
                }
                if (c.Habit == Habit.Drive)
                {
                    // Cars on the streets below. They start again far ahead when they leave the picture.
                    float z = ball.Z - 40 + M.Frac((c.Home.Z + c.Side * time * (7 + 5 * c.Phase) - ball.Z) / 170f) * 170f, edge = M.Smooth(Math.Min(z - ball.Z + 40, ball.Z + 130 - z) / 6), x = w.TrackX(z) + c.Home.X; o.Add(new Part(MeshId.Matatu, new Vector3(x, w.GroundAt(x, z) + .15f, z), M.AxisAngle(Vector3.UnitY, c.Side > 0 ? 0 : M.PI), Vector3.One * (c.Scale * edge), (int)(c.Phase * 40) & 3)); continue;
                }
                if (c.Habit == Habit.Leap)
                {
                    // A dolphin: mostly under water, then one long jump beside the track.
                    if (dz < -20 || dz > 110) continue; float q = M.Frac(time / 3.4f + c.Phase); if (q > .55f) continue; float u = q / .55f, dir = c.Side; var at = c.Home + new Vector3(0, -1.6f + 5.4f * 4 * u * (1 - u) * .8f, (u - .5f) * 11 * dir);
                    Pose(c.Kind, at, M.Then(M.AxisAngle(Vector3.UnitX, -(1 - 2 * u) * 1.0f), M.AxisAngle(Vector3.UnitY, dir > 0 ? 0 : M.PI)), c.Scale * Grown(110 - dz), time, 0, 0, 0, 0, o); continue;
                }
                if (c.Habit == Habit.Cheer && (dz > 72 * Reach || (HideGreeters && c.Started > 0))) continue;
                if (c.Habit != Habit.Herd && (dz < (s.State == SimState.Won ? -75 : c.Habit == Habit.Fly ? -65 : -30) || dz > 105 * Reach)) continue; float t = time + c.Phase * 7, size = c.Scale * Grown((c.Habit == Habit.Cheer ? 72 : 105) * Reach - dz);
                if (c.Habit == Habit.Graze)
                {
                    float cyc = M.Frac(t / 11f), eat = M.Smooth(cyc * 6) * (1 - M.Smooth((cyc - .55f) * 6)); var d = ball - c.Home; float want = (float)Math.Atan2(d.X, d.Z) - c.Yaw; want = (float)Math.Atan2(M.Sin(want), M.Cos(want));
                    float see = M.Clamp01(1.4f - d.Length() / 32f) * (1 - eat); Pose(c.Kind, c.Home, M.AxisAngle(Vector3.UnitY, c.Yaw), size, t, 0, 0, eat, M.Clamp(want, -1.1f, 1.1f) * see, o);
                }
                else if (c.Habit == Habit.Cheer)
                {
                    // Waits and sways, then jumps for joy when the ball lands.
                    bool hello = c.Started > 0, joy = hello || s.State == SimState.Won || s.State == SimState.Jumping; if (!joy) c.JoyAt = -1; else if (c.JoyAt < 0 || c.JoyAt > time) c.JoyAt = time;
                    // The first jump starts from the ground, and the arms go up smoothly.
                    float since = joy && !hello ? time - c.JoyAt : 0, k = hello ? 1 : joy ? M.Smooth(since / .3f) : 0, beat = hello ? time * 2.1f + c.Phase : time * .7f + c.Phase, jump = hello ? beat : Math.Max(0, since - M.Frac(c.Phase) * .25f) * 2.1f; float hop = joy ? M.Abs(M.Sin(jump * M.PI)) * (hello ? .22f : .7f) * c.Scale : 0;
                    Pose(c.Kind, c.Home + new Vector3(0, hop, 0), M.Then(M.AxisAngle(Vector3.UnitZ, M.Sin(beat * M.PI) * .03f * (1 - k) + M.Sin(jump * M.PI) * .10f * k), M.AxisAngle(Vector3.UnitY, c.Yaw)), size, hello ? t * 2.4f : t + since * 1.4f, hello ? beat : beat + since * 1.4f, .55f * k, -.35f * k, M.Sin(t * .8f) * .35f, o);
                }
                else if (c.Habit == Habit.Wander)
                {
                    const float R = 3.4f; float speed = .85f * c.Scale, a = c.Side * t * speed / R; float x = c.Home.X + M.Cos(a) * R, z = c.Home.Z + M.Sin(a) * R; var p = new Vector3(x, w.GroundAt(x, z), z);
                    Pose(c.Kind, p, M.AxisAngle(Vector3.UnitY, (float)Math.Atan2(-M.Sin(a) * c.Side, M.Cos(a) * c.Side)), size, t, t * speed / (2.1f * c.Scale), 1, 0, M.Sin(t * .6f) * .5f, o);
                }
                else if (c.Habit == Habit.Herd)
                {
                    if (c.Started < 0) { if (dz < 34 && s.State != SimState.Ready) c.Started = time + c.Phase * .5f; } if (c.Started > time + 5 || s.State == SimState.Ready) c.Started = -1;   // a new try: the herd waits again
                    float run = c.Started >= 0 ? Math.Max(0, time - c.Started) : 0, z = c.Home.Z + run * 12.5f - 3 * (1 - M.Exp(-run)); if (z - ball.Z > 105 || z - ball.Z < (s.State == SimState.Won ? -75 : -25)) continue;
                    float x0 = w.HerdX(z, c.Home.X), x1 = w.HerdX(z + 1, c.Home.X); var p = new Vector3(x0, Math.Max(w.GroundAt(x0, z), w.WaterAt(x0, z) - .75f), z); Pose(c.Kind, p, M.AxisAngle(Vector3.UnitY, (float)Math.Atan2(x1 - x0, 1)), c.Scale * Grown(105 - (z - ball.Z)), t, run * 2.3f + c.Phase, run > 0 ? 2 : 0, run > 0 ? 0 : .8f, 0, o);
                }
                else
                {
                    float a = c.Side * time * .16f + c.Phase, R = 26 + c.Phase * 5; var p = c.Home + new Vector3(M.Cos(a) * R, M.Sin(time * .7f + c.Phase * 9) * 1.2f, M.Sin(a) * R); bool glide = M.Frac(t / 5) > .7f;
                    Pose(c.Kind, p, M.Then(M.AxisAngle(Vector3.UnitZ, .25f * c.Side), M.AxisAngle(Vector3.UnitY, (float)Math.Atan2(-M.Sin(a) * c.Side, M.Cos(a) * c.Side))), size, t, glide ? .02f : t * 2.4f, 1, 0, 0, o);
                }
            }
        }
    }
}
