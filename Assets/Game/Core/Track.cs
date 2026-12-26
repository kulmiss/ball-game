using System;
using System.Collections.Generic;
using System.Numerics;

namespace BallGame.Core
{
    /// <summary>A coordinate frame on the track: position plus right, up and forward.</summary>
    public struct Frame
    {
        public Vector3 P, R, U, F;
        /// <summary>Half of the track width here.</summary>
        public float W;
        public Vector3 At(float x, float y, float z = 0) => P + R * x + U * y + F * z;
        public Quaternion Rot => M.Basis(R, U, F);
        public static Frame Lerp(in Frame a, in Frame b, float t)
        {
            Frame f;
            f.P = Vector3.Lerp(a.P, b.P, t);
            f.R = M.Norm(Vector3.Lerp(a.R, b.R, t));
            f.U = M.Norm(Vector3.Lerp(a.U, b.U, t));
            f.F = M.Norm(Vector3.Lerp(a.F, b.F, t));
            f.W = M.Lerp(a.W, b.W, t);
            return f;
        }
    }

    /// <summary>One solid strip of track. A level is several ribbons with gaps between them.</summary>
    public sealed class Ribbon
    {
        public readonly List<Frame> Pts = new List<Frame>();
        /// <summary>Distance along the guide line for each point.</summary>
        public readonly List<float> S = new List<float>();
        /// <summary>Curb height on the left and right for each point. 0 means no curb.</summary>
        public readonly List<float> RailL = new List<float>();
        public readonly List<float> RailR = new List<float>();
        public float S0 => S[0];
        public float S1 => S[S.Count - 1];
        /// <summary>Changes the surface colour: 0 normal, 1 ramp, 2 finish, 3 hidden path.</summary>
        public int Style;
        public void Add(in Frame f, float s, float railL, float railR)
        { Pts.Add(f); S.Add(s); RailL.Add(railL); RailR.Add(railR); }
    }

    public enum PowerKind { Magnet = 0, Shield = 1, Boost = 2 }
    public enum LevelKind { Normal, Bonus, Boss }
    public enum BossKind { None, Rhino, Harbour, Carts, Matatu, Snowball, Boulder }
    /// <summary>What the player has to do besides reaching the finish.</summary>
    public enum Goal { Finish, Clock, Coins, Rival, Escape }
    /// <summary>Time of day and weather.</summary>
    public enum Look { Day, Morning, Sunset, Night, Mist, Storm, Cave }
    /// <summary>What stands beside the track.</summary>
    public enum Place { Plain, River, Village, Canyon, Forest, Cave }

    /// <summary>What the magic gates turn the ball into.</summary>
    public enum Form { Normal, Giant, Tiny, Balloon }
    /// <summary>A stretch between two magic gates. The ball has the form as long as it is there.</summary>
    public struct Zone { public float A, B; public Form Form; }

    public struct Coin { public Vector3 P; public float S; }
    public struct PowerUp { public Vector3 P; public float S; public PowerKind Kind; }
    public struct Checkpoint { public float S; }
    public struct Pad { public Frame F; public float HalfLen; public int Mult; }

    /// <summary>The opening part of a split. Each entry is one metre.</summary>
    public sealed class Fork { public float S0; public readonly List<float> L = new List<float>(), R = new List<float>(); public float S1 => S0 + L.Count - 1; }

    public sealed class LevelData
    {
        public int Number;
        public int World;               // 0..4
        public int IndexInWorld;        // 1..20
        public LevelKind Kind;
        public BossKind Boss;
        public float TimeLimit;         // bonus levels, and levels against the clock
        public Goal Goal; public Look Look; public Place Place;
        /// <summary>The name of the level and what to do. Empty for levels that have none of their own yet.</summary>
        public string Title = "", Say = "";
        /// <summary>Coins needed at the finish line.</summary>
        public int Need;
        /// <summary>Speed of the rival ball, and strength of the wind.</summary>
        public float RivalPace, Wind;
        /// <summary>Where the ball is a giant, tiny or a balloon.</summary>
        public readonly List<Zone> Zones = new List<Zone>();
        public Form FormAt(float s) { foreach (var z in Zones) if (s >= z.A && s < z.B) return z.Form; return Form.Normal; }
        /// <summary>Stretches that run through rock.</summary>
        public readonly List<(float A, float B)> Tunnels = new List<(float A, float B)>();
        /// <summary>Places where the track splits in two: the two ways, and how far their inner edges are from the guide line. L is the left one.</summary>
        public readonly List<Fork> Forks = new List<Fork>();
        /// <summary>Stretches of the guide line without any track below.</summary>
        public List<(float A, float B)> Gaps { get { if (_gaps == null) FindGaps(); return _gaps; } } List<(float A, float B)> _gaps;
        void FindGaps()
        {
            _gaps = new List<(float A, float B)>(); float from = -1; for (int s = 0; s < FinishS; s++)
            {
                bool on = false; foreach (var b in Ribbons) if (s >= b.S0 && s + 1 <= b.S1) { on = true; break; }
                if (!on && from < 0) from = s; if (on && from >= 0) { _gaps.Add((from, s)); from = -1; }
            }
        }
        /// <summary>One frame per metre along the whole level, including over gaps.</summary>
        public readonly List<Frame> Guide = new List<Frame>();
        public readonly List<Ribbon> Ribbons = new List<Ribbon>();
        public readonly List<Obstacle> Obstacles = new List<Obstacle>();
        public readonly List<Coin> Coins = new List<Coin>();
        public readonly List<PowerUp> Powers = new List<PowerUp>();
        public readonly List<Checkpoint> Checkpoints = new List<Checkpoint>();
        public readonly List<Pad> Pads = new List<Pad>();
        /// <summary>The land and the water below the track, if the game has set them. Water is far below zero where there is none.</summary>
        public Func<float, float, float> Ground, Water;
        /// <summary>A copy that only looks ahead. It leaves out what cannot change the run, such as pots that already fly.</summary>
        public bool Thinking;

        /// <summary>Finds where a small ball touches the track: the top, an edge or a rail. s is its place along the track and follows it.</summary>
        public bool TouchTrack(Vector3 p, float r, ref float s, out Vector3 n, out float depth)
        {
            n = Vector3.UnitY; depth = 0; s = M.Clamp(s, 0, Guide.Count - 1.01f);
            for (int k = 0; k < 8; k++)
            {
                int g = (int)M.Clamp(s, 0, Guide.Count - 2); var d = Guide[g + 1].P - Guide[g].P; float to = M.Clamp(g + Vector3.Dot(p - Guide[g].P, d) / d.LengthSquared(), 0, Guide.Count - 1.01f);
                if ((int)to == g) { s = to; break; } s = M.Clamp(to, s - 1.5f, s + 1.5f);
            }
            foreach (var b in Ribbons)
            {
                if (s < b.S0 - 2 || s > b.S1 + 2) continue; var pts = b.Pts; int last = pts.Count - 1, i = (int)M.Clamp(s - b.S0, 0, last - 1); float t = 0;
                for (int k = 0; k < 4; k++) { var d = pts[i + 1].P - pts[i].P; t = Vector3.Dot(p - pts[i].P, d) / d.LengthSquared(); if (t < 0 && i > 0) i--; else if (t > 1 && i < last - 1) i++; else break; }
                float tc = M.Clamp01(t); var f = Frame.Lerp(pts[i], pts[i + 1], tc); var rel = p - f.P; float x = Vector3.Dot(rel, f.R), h = Vector3.Dot(rel, f.U), ax = M.Abs(x), side = x < 0 ? -1 : 1;
                if (h < -1.2f || h > r + 1.5f || ax > f.W + r + .4f) continue;
                if (t >= 0 && t <= 1 && ax <= f.W) { if (h < -.6f) continue; if (r - h > depth) { depth = r - h; n = f.U; } }
                else { var q = f.P + f.R * M.Clamp(x, -f.W, f.W) + f.U * M.Clamp(h, -.7f, 0); var e = p - q; float l = e.Length(); if (l > 1e-4f && r - l > depth) { depth = r - l; n = e / l; } }
                float rail = x < 0 ? M.Lerp(b.RailL[i], b.RailL[i + 1], tc) : M.Lerp(b.RailR[i], b.RailR[i + 1], tc); if (rail <= .05f || t < 0 || t > 1) continue;
                float dx = ax - M.Clamp(ax, f.W, f.W + .35f), dy = h - M.Clamp(h, 0, rail), dd = M.Sqrt(dx * dx + dy * dy); if (dd > 1e-4f && r - dd > depth) { depth = r - dd; n = f.R * (side * dx / dd) + f.U * (dy / dd); }
            }
            return depth > 0;
        }
        public Vector3? Lantern;
        public float LanternS;
        public float FinishS;
        /// <summary>Names of the sections used, for tests and tuning.</summary>
        public readonly List<string> Sections = new List<string>();

        public Frame At(float s)
        {
            s = M.Clamp(s, 0, Guide.Count - 1.001f);
            int i = (int)s;
            return Frame.Lerp(Guide[i], Guide[i + 1], s - i);
        }
    }
}
