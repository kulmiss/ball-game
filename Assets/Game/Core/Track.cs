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
    public enum BossKind { None, Rhino, Harbour, Carts, Matatu, Snowball }

    public struct Coin { public Vector3 P; public float S; }
    public struct PowerUp { public Vector3 P; public float S; public PowerKind Kind; }
    public struct Checkpoint { public float S; }
    public struct Pad { public Frame F; public float HalfLen; public int Mult; }

    public sealed class LevelData
    {
        public int Number;
        public int World;               // 0..4
        public int IndexInWorld;        // 1..20
        public LevelKind Kind;
        public BossKind Boss;
        public float TimeLimit;         // bonus levels only
        /// <summary>One frame per metre along the whole level, including over gaps.</summary>
        public readonly List<Frame> Guide = new List<Frame>();
        public readonly List<Ribbon> Ribbons = new List<Ribbon>();
        public readonly List<Obstacle> Obstacles = new List<Obstacle>();
        public readonly List<Coin> Coins = new List<Coin>();
        public readonly List<PowerUp> Powers = new List<PowerUp>();
        public readonly List<Checkpoint> Checkpoints = new List<Checkpoint>();
        public readonly List<Pad> Pads = new List<Pad>();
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
