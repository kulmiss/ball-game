using System.Collections.Generic;
using System.Numerics;

namespace BallGame.Core
{
    public enum ObstacleKind
    {
        Hammer, SpinBar, Zebra,            // world 1
        Platform, BoatBoom, Coconuts,      // world 2
        Pusher, Handcart, Drum,            // world 3
        Tiles, Matatus, Boda,              // world 4
        Bridge, Snowball, Lobelia,         // world 5
        Spring, Dash, Geyser, Log, Gate, Pots,   // first seen in world 1
        Holes, Thorn                            // for the tiny ball and the balloon
    }

    public enum MeshId
    {
        Beam, Post, Rod, HammerHead, SpinPost, SpinBar, Zebra, Deck, Platform, Boat, Boom, Marker, Coconut,
        PusherHead, PusherBase, Cart, Drum, Tile, Matatu, Boda, Bridge, Chain, Snowball, LobeliaCore, Leaf,
        Rhino, BossMatatu, BossSnowball,
        /// <summary>A sculpted model. The variant is its number in ModelBank.</summary>
        Model,
        /// <summary>A hot-air balloon in the sky.</summary>
        Balloon,
        Spring, Dash, Vent, Water, Log, Gate, Pot, Boulder, Rival,
        MagicGate, Basket, HoleWall, Thorn
    }

    /// <summary>One visible piece of an obstacle for this frame.</summary>
    public struct Part
    {
        public MeshId Mesh; public Vector3 P; public Quaternion Q; public Vector3 Scale; public int Variant;
        /// <summary>Never dissolves in front of the camera: the chasing boss.</summary>
        public bool Solid;
        public Part(MeshId m, Vector3 p, Quaternion q, Vector3 s, int v = 0) { Mesh = m; P = p; Q = q; Scale = s; Variant = v; Solid = false; }
    }

    public struct Ball
    {
        public Vector3 P, V;
        public bool Grounded;
        public float S;     // distance along the guide line
    }

    public abstract class Obstacle
    {
        public const float BallR = 0.5f;
        public readonly ObstacleKind Kind;
        public readonly float S;
        public readonly Frame F;
        public readonly float W;
        public float Phase, Period = 3f, Side = 1f;
        public Shape[] Shapes;
        /// <summary>How much room it needs beside the track: to each side from the middle, and along the track. Scenery stays out of there.</summary>
        public virtual (float Side, float Along) Room => (W + 1.6f, 3.5f);
        /// <summary>True if something of this size at this place would stand in the way of the obstacle.</summary>
        public bool Blocks(Vector3 p, float rad) { var d = p - F.P; var room = Room; return M.Abs(Vector3.Dot(d, F.R)) < room.Side + rad && M.Abs(Vector3.Dot(d, F.F)) < room.Along + rad; }
        /// <summary>Stands between two posts, which are solid.</summary>
        public virtual bool Posts => false;
        /// <summary>Memory that must be copied when the game state is copied.</summary>
        public float[] St = new float[0];
        /// <summary>How far before and after S this obstacle is simulated.</summary>
        public float Reach = 14f;

        protected Obstacle(ObstacleKind k, float s, in Frame f, int shapes)
        {
            Kind = k; S = s; F = f; W = f.W; Shapes = new Shape[shapes];
            for (int i = 0; i < shapes; i++) { Shapes[i].On = true; Shapes[i].Q = Quaternion.Identity; }
        }
        protected float Cycle(float t) => M.Frac(t / Period + Phase);
        public abstract void Step(float t, float dt, in Ball b);
        public virtual void OnTouch(int shape, in Ball b) { }
        /// <summary>Nothing may appear so close before the ball that there is no time to move aside. It then comes with the next round.</summary>
        protected static bool TooNear(Vector3 p, in Ball b) => (p - b.P).LengthSquared() < 15 * 15;
        public abstract void Parts(float t, List<Part> o);
        public virtual void Reset() { for (int i = 0; i < St.Length; i++) St[i] = 0; Broke = 0; ClearMotion(); }
        /// <summary>When a giant ball smashed it, or 0, and how fast that ball was.</summary>
        public float Broke; public Vector3 Push;
        public void Break(float t, Vector3 v) { Broke = t; Push = v; }
        /// <summary>How high a thrown piece is after a time. It bounces once and then lies still.</summary>
        static float Height(float h, float up, float k)
        {
            const float g = 24; h = System.Math.Max(0, h); float t = (up + M.Sqrt(up * up + 2 * g * h)) / g; if (k < t) return h + up * k - g * .5f * k * k;
            k -= t; float v = .38f * (g * t - up); return k < 2 * v / g ? v * k - g * .5f * k * k : 0;
        }
        /// <summary>The visible pieces. A smashed obstacle flies apart and its pieces shrink away.</summary>
        public void Draw(float t, List<Part> o)
        {
            int n = o.Count; if (Broke <= 0) { Parts(t, o); return; }
            Parts(Broke, o); int end = o.Count; float k = System.Math.Max(0, t - Broke), size = 1 - M.Smooth((k - .8f) / .7f);
            for (int i = n; i < end; i++)
            {
                var q = o[i]; if (q.Mesh == MeshId.Deck) { o.Add(q); continue; } if (size <= .01f) continue;
                // Long posts and beams break into three.
                bool post = q.Mesh == MeshId.Post, beam = q.Mesh == MeshId.Beam || q.Mesh == MeshId.HoleWall; int cuts = post || beam ? 3 : 1; var axis = M.Rot(q.Q, post ? Vector3.UnitY : Vector3.UnitX) * ((post ? q.Scale.Y : q.Scale.X) / 3);
                for (int c = 0; c < cuts; c++)
                {
                    int id = (i - n) * 3 + c; var p = q; if (cuts == 3) { p.P += axis * (c - 1); if (post) p.Scale.Y /= 3; else p.Scale.X /= 3; }
                    float a = id * 2.4f, h = Vector3.Dot(p.P - F.P, F.U); var way = Push * (.55f + .13f * (id % 4)) + F.R * ((M.Cos(a) < 0 ? -1 : 1) * (4 + id % 3 * 1.5f)) + F.F * (M.Sin(a) * 2.5f); way.Y = 0;
                    p.P += way * (k < 1 ? k : 1 + (k - 1) * .4f) + F.U * (Height(h - .4f, 3 + id % 3 * 2, k) - (h - .4f)); p.Q = Quaternion.Normalize(M.AxisAngle(M.Norm(new Vector3(M.Cos(a), .4f, M.Sin(a))), System.Math.Min(k, 1.2f) * (5 + id % 3 * 2)) * p.Q); p.Scale *= size; o.Add(p);
                }
            }
            o.RemoveRange(n, end - n);
        }
        public void ClearMotion() { for (int i = 0; i < Shapes.Length; i++) Shapes[i].HasPrev = false; }
        protected static readonly Vector3 One = Vector3.One;

        /// <summary>The arch that hammers and snowballs hang from.</summary>
        protected void Gantry(float height, List<Part> o)
        {
            var q = F.Rot; float x = W + 0.9f;
            o.Add(new Part(MeshId.Post, F.At(-x, height * 0.5f - 1f), q, new Vector3(0.55f, height + 2f, 0.55f)));
            o.Add(new Part(MeshId.Post, F.At(x, height * 0.5f - 1f), q, new Vector3(0.55f, height + 2f, 0.55f)));
            o.Add(new Part(MeshId.Beam, F.At(0, height), q, new Vector3(2f * x + 1.1f, 0.62f, 0.62f)));
        }
    }

    /// <summary>Swings a barrel hammer across the track.</summary>
    public sealed class Hammer : Obstacle
    {
        const float H = 6f, Arm = 5.05f;
        public float Swing = 62f * M.Deg;
        public Hammer(float s, in Frame f) : base(ObstacleKind.Hammer, s, f, 1)
        { Shapes[0].Kind = ShapeKind.Capsule; Shapes[0].R = 0.75f; Shapes[0].Half = new Vector3(0.65f, 0, 0); }
        public override bool Posts => true;
        float Angle(float t) => Swing * M.Sin((t / Period + Phase) * 2 * M.PI);
        public override void Step(float t, float dt, in Ball b)
        {
            float a = Angle(t);
            Shapes[0].Set(F.At(M.Sin(a) * Arm, H - M.Cos(a) * Arm), M.Then(M.AxisAngle(Vector3.UnitZ, a), F.Rot));
        }
        public override void Parts(float t, List<Part> o)
        {
            Gantry(H, o);
            float a = Angle(t); var q = M.Then(M.AxisAngle(Vector3.UnitZ, a), F.Rot);
            o.Add(new Part(MeshId.Rod, F.At(M.Sin(a) * Arm * .5f, H - M.Cos(a) * Arm * .5f), q, new Vector3(0.22f, Arm, 0.22f)));
            o.Add(new Part(MeshId.HammerHead, F.At(M.Sin(a) * Arm, H - M.Cos(a) * Arm), q, One, (int)(Phase * 97) % 3));
        }
    }

    /// <summary>A bar that turns around a post in the middle of the track.</summary>
    public sealed class SpinBar : Obstacle
    {
        public SpinBar(float s, in Frame f) : base(ObstacleKind.SpinBar, s, f, 2)
        {
            Shapes[0].Kind = ShapeKind.Capsule; Shapes[0].R = 0.28f; Shapes[0].Half = new Vector3(W * 0.88f, 0, 0);
            Shapes[1].Kind = ShapeKind.Sphere; Shapes[1].R = 0.55f;
        }
        Quaternion Turn(float t) => M.Then(M.AxisAngle(Vector3.UnitY, (t / Period + Phase) * 2 * M.PI * Side), F.Rot);
        public override void Step(float t, float dt, in Ball b)
        { Shapes[0].Set(F.At(0, 0.55f), Turn(t)); Shapes[1].Set(F.At(0, 0.4f), F.Rot); }
        public override void Parts(float t, List<Part> o)
        {
            o.Add(new Part(MeshId.SpinPost, F.P, F.Rot, One));
            o.Add(new Part(MeshId.SpinBar, F.At(0, 0.55f), Turn(t), new Vector3(W * 0.88f, 1, 1)));
        }
    }

    /// <summary>Things that cross from one side to the other in a line: zebras, carts and matatus.</summary>
    public abstract class Crossing : Obstacle
    {
        protected int N; protected float Span, Spacing, Y; protected MeshId Mesh;
        protected Crossing(ObstacleKind k, float s, in Frame f, int n) : base(k, s, f, n + 2) { N = n; for (int i = n; i < n + 2; i++) { Shapes[i].Kind = ShapeKind.Box; Shapes[i].Touch = Touch.Floor; } }
        /// <summary>Lane direction for item i: 1 goes right, -1 goes left.</summary>
        protected virtual float Dir(int i) => Side;
        protected virtual float Z(int i) => 0;
        protected float X(float t, int i) => (M.Frac(t / Period + Phase - i * Spacing) * 2f - 1f) * Span * Dir(i);
        Quaternion Face(int i) => M.Then(M.AxisAngle(Vector3.UnitY, Dir(i) * M.PI * 0.5f), F.Rot);
        protected Quaternion ShapeRot(int i) => Shapes[i].Kind == ShapeKind.Capsule ? F.Rot : Face(i);
        public override void Step(float t, float dt, in Ball b)
        {
            for (int i = 0; i < N; i++) Shapes[i].Set(F.At(X(t, i), Y, Z(i)), ShapeRot(i));
            // The wooden floors beside the track are solid.
            for (int k = 0; k < 2; k++) { ref var q = ref Shapes[N + k]; q.Half = new Vector3((Span - W + 1f) * .5f, .25f, DeckLen * .5f); q.Set(F.At((k * 2 - 1) * (W + Span) * 0.5f, -0.3f, DeckZ), F.Rot); }
        }
        public override void Parts(float t, List<Part> o)
        {
            for (int k = -1; k <= 1; k += 2)
                o.Add(new Part(MeshId.Deck, F.At(k * (W + Span) * 0.5f, -0.3f, DeckZ), F.Rot, new Vector3(Span - W + 1f, 0.5f, DeckLen)));
            for (int i = 0; i < N; i++)
            {
                float x = X(t, i), edge = Span - M.Abs(x);
                float sc = M.Clamp01(edge / 1.2f);           // grows in and out at the ends
                if (sc < 0.02f) continue;
                o.Add(new Part(Mesh, F.At(x, 0, Z(i)), Face(i), One * sc, i));
            }
        }
        public override (float Side, float Along) Room => (Span + 2, System.Math.Max(3.5f, M.Abs(DeckZ) + DeckLen * .5f + .4f));
        protected virtual float DeckLen => 2.4f;
        protected virtual float DeckZ => 0f;
    }

    public sealed class ZebraCrossing : Crossing
    {
        public ZebraCrossing(float s, in Frame f, int n) : base(ObstacleKind.Zebra, s, f, n)
        {
            Span = W + 5f; Spacing = 0.17f; Y = 0.85f; Mesh = MeshId.Zebra; Period = 5f;
            for (int i = 0; i < n; i++) { Shapes[i].Kind = ShapeKind.Capsule; Shapes[i].R = 0.5f; Shapes[i].Half = new Vector3(0.6f, 0, 0); }
        }
    }

    public sealed class HandcartCrossing : Crossing
    {
        public HandcartCrossing(float s, in Frame f, int n) : base(ObstacleKind.Handcart, s, f, n)
        {
            Span = W + 5f; Spacing = 0.5f; Y = 0.95f; Mesh = MeshId.Cart; Period = 5f;
            for (int i = 0; i < n; i++) { Shapes[i].Kind = ShapeKind.Box; Shapes[i].Half = new Vector3(0.75f, 0.75f, 1.25f); }
        }
    }

    public sealed class MatatuCrossing : Crossing
    {
        public MatatuCrossing(float s, in Frame f) : base(ObstacleKind.Matatus, s, f, 4)
        {
            Span = W + 9f; Spacing = 0.25f; Y = 1.15f; Mesh = MeshId.Matatu; Period = 5f; Reach = 18f;
            for (int i = 0; i < 4; i++) { Shapes[i].Kind = ShapeKind.Box; Shapes[i].Half = new Vector3(0.95f, 1.0f, 2.0f); }
        }
        protected override float Dir(int i) => (i & 1) == 0 ? Side : -Side;
        protected override float Z(int i) => (i & 1) == 0 ? -2.6f : 2.6f;
        protected override float DeckLen => 8.4f;
    }

    /// <summary>A platform that travels over a gap.</summary>
    public sealed class MovingPlatform : Obstacle
    {
        public readonly float Gap; public const float Len = 5f;
        readonly Frame _a, _b;
        public MovingPlatform(float s, in Frame start, in Frame end, float gap) : base(ObstacleKind.Platform, s, Frame.Lerp(start, end, 0.5f), 1)
        {
            Gap = gap; _a = start; _b = end; Period = 5f; Reach = 20f;
            Shapes[0].Kind = ShapeKind.Box; Shapes[0].Touch = Touch.Floor;
            Shapes[0].Half = new Vector3(W, 0.3f, Len * 0.5f);
        }
        // Waits at each side, then glides across.
        public float K(float t)
        {
            float c = Cycle(t);
            if (c < 0.22f) return 0;
            if (c < 0.5f) return M.Smooth((c - 0.22f) / 0.28f);
            if (c < 0.72f) return 1;
            return 1 - M.Smooth((c - 0.72f) / 0.28f);
        }
        Vector3 Pos(float t)
        {
            var dir = M.Norm(_b.P - _a.P); float L = (_b.P - _a.P).Length();
            float half = Len * 0.5f + 0.05f;
            return _a.P + dir * M.Lerp(half, L - half, K(t)) - F.U * 0.3f;
        }
        public override void Step(float t, float dt, in Ball b) => Shapes[0].Set(Pos(t), F.Rot);
        public override void Parts(float t, List<Part> o) => o.Add(new Part(MeshId.Platform, Pos(t), F.Rot, new Vector3(2 * W, 0.6f, Len)));
    }

    /// <summary>A wooden tower beside the track whose pole sweeps over it.</summary>
    public sealed class BoatBoom : Obstacle
    {
        readonly float _len;
        public BoatBoom(float s, in Frame f) : base(ObstacleKind.BoatBoom, s, f, 1)
        {
            Period = 4f; _len = 2 * W + 0.8f;
            Shapes[0].Kind = ShapeKind.Capsule; Shapes[0].R = 0.3f; Shapes[0].Half = new Vector3(_len * 0.5f, 0, 0);
        }
        // 0 points along the track and is out of the way, 1 lies across it.
        float K(float t) { float c = Cycle(t); return c < 0.45f ? 0 : c < 0.65f ? M.Smooth((c - 0.45f) / 0.2f) : c < 0.75f ? 1 : 1 - M.Smooth((c - 0.75f) / 0.25f); }
        void Pose(float t, out Vector3 p, out Quaternion q)
        {
            float a = (1 - K(t)) * 1.75f;                       // angle away from "across"
            float dirX = -Side * M.Cos(a), dirZ = M.Sin(a);
            var pivot = F.At(Side * (W + 1.1f), 0.6f);
            var d = F.R * dirX + F.F * dirZ;
            p = pivot + d * (_len * 0.5f);
            q = M.Basis(d, F.U, Vector3.Cross(d, F.U));
        }
        public override void Step(float t, float dt, in Ball b) { Pose(t, out var p, out var q); Shapes[0].Set(p, q); }
        public override void Parts(float t, List<Part> o)
        {
            o.Add(new Part(MeshId.Boat, F.At(Side * (W + 2.2f), -1.2f), M.AxisAngle(Vector3.UnitY, (float)System.Math.Atan2(F.F.X, F.F.Z)), new Vector3(Side, 1, 1)));
            Pose(t, out var p, out var q);
            o.Add(new Part(MeshId.Boom, p, q, new Vector3(_len, 1, 1)));
        }
    }

    /// <summary>Coconuts fall on marked spots, then roll off to the side.</summary>
    public sealed class Coconuts : Obstacle
    {
        readonly float[] _x, _z;
        public Coconuts(float s, in Frame f, ref Rng r, int n) : base(ObstacleKind.Coconuts, s, f, n)
        {
            Period = 3.4f; _x = new float[n]; _z = new float[n];
            for (int i = 0; i < n; i++)
            {
                _z[i] = (i - (n - 1) * 0.5f) * 3.2f; _x[i] = r.Range(-0.6f, 0.6f) * W;
                Shapes[i].Kind = ShapeKind.Sphere; Shapes[i].R = 0.5f;
            }
        }
        const float Warn = 0.32f, Land = 0.48f;
        bool Pose(float t, int i, out Vector3 p, out float roll)
        {
            float c = M.Frac(t / Period + Phase + i * 0.31f); roll = 0; p = F.P;
            if (c < Warn) return false;
            float x = _x[i], y;
            if (c < Land) { float k = (c - Warn) / (Land - Warn); y = 0.5f + 9f * (1 - k * k); }
            else
            {
                float tt = (c - Land) * Period; float dir = x > 0 ? 1 : -1;
                float d = 4.2f * tt; x += dir * d; roll = -dir * d / 0.5f;
                y = 0.5f + 0.5f * M.Abs(M.Sin(tt * 7f)) * M.Exp(-tt * 3f);
                float over = M.Abs(x) - W - 0.2f;
                if (over > 0) y -= over * over * 1.2f;
            }
            p = F.At(x, y, _z[i]); return true;
        }
        public override void Step(float t, float dt, in Ball b)
        {
            for (int i = 0; i < Shapes.Length; i++)
            {
                bool on = Pose(t, i, out var p, out _);
                if (!on) Shapes[i].HasPrev = false;
                Shapes[i].On = on;
                if (on) Shapes[i].Set(p, F.Rot);
            }
        }
        public override void Parts(float t, List<Part> o)
        {
            for (int i = 0; i < Shapes.Length; i++)
            {
                float c = M.Frac(t / Period + Phase + i * 0.31f);
                if (c < Land) o.Add(new Part(MeshId.Marker, F.At(_x[i], 0.04f, _z[i]), F.Rot, One * (0.6f + 0.4f * c / Land)));
                if (Pose(t, i, out var p, out var roll)) o.Add(new Part(MeshId.Coconut, p, M.Then(M.AxisAngle(Vector3.UnitZ, roll), F.Rot), One));
            }
        }
    }

    /// <summary>A padded block that shoots out from the side.</summary>
    public sealed class Pusher : Obstacle
    {
        readonly float _travel; const float HX = 1.1f;
        public Pusher(float s, in Frame f) : base(ObstacleKind.Pusher, s, f, 2)
        {
            Period = 3f; _travel = W * 1.25f;
            Shapes[0].Kind = Shapes[1].Kind = ShapeKind.Box; Shapes[0].Half = new Vector3(HX, 0.7f, 1.1f);
        }
        float K(float t) { float c = Cycle(t); return c < 0.5f ? 0 : c < 0.6f ? M.Smooth((c - 0.5f) / 0.1f) : c < 0.7f ? 1 : 1 - M.Smooth((c - 0.7f) / 0.3f); }
        Vector3 Pos(float t) => F.At(Side * (W + HX + 0.4f - K(t) * _travel), 0.75f);
        /// <summary>Where the rod behind the head is and how long it is. The rod is solid too.</summary>
        (Vector3 Mid, float Long) Rod(float t) { float reach = K(t) * _travel + 0.3f; return (F.At(Side * (W + 2.7f - reach * 0.5f), 0.75f), reach + 0.6f); }
        public override void Step(float t, float dt, in Ball b) { Shapes[0].Set(Pos(t), F.Rot); var r = Rod(t); Shapes[1].Half = new Vector3(r.Long * .5f, .2f, .2f); Shapes[1].Set(r.Mid, F.Rot); }
        public override void Parts(float t, List<Part> o)
        {
            o.Add(new Part(MeshId.PusherBase, F.At(Side * (W + 2.9f), 0.2f), F.Rot, new Vector3(Side, 1, 1)));
            var r = Rod(t); o.Add(new Part(MeshId.Rod, r.Mid, M.Then(M.AxisAngle(Vector3.UnitZ, M.PI / 2), F.Rot), new Vector3(0.45f, r.Long, 0.45f)));
            o.Add(new Part(MeshId.PusherHead, Pos(t), F.Rot, new Vector3(Side, 1, 1)));
        }
    }

    /// <summary>A big drum that bounces the ball away.</summary>
    public sealed class Drum : Obstacle
    {
        public const float Rad = 1.0f; readonly float _x;
        public Drum(float s, in Frame f, float x) : base(ObstacleKind.Drum, s, f, 1)
        {
            _x = x; St = new float[1];
            Shapes[0].Kind = ShapeKind.Sphere; Shapes[0].R = Rad; Shapes[0].Touch = Touch.Bumper;
        }
        public override void Step(float t, float dt, in Ball b)
        { if (St[0] > 0) St[0] -= dt; Shapes[0].Set(F.At(_x, 0.5f), F.Rot); }
        public override void OnTouch(int i, in Ball b) => St[0] = 0.35f;
        public override void Parts(float t, List<Part> o)
        {
            float k = St[0] > 0 ? 1 + 0.35f * M.Sin(St[0] / 0.35f * M.PI) : 1 + 0.03f * M.Sin((t * 2f + Phase) * M.PI * 2);
            o.Add(new Part(MeshId.Drum, F.At(_x, 0), F.Rot, new Vector3(k, 2 - k, k)));
        }
    }

    /// <summary>Tiles that crack when touched and then drop.</summary>
    public sealed class BreakingTiles : Obstacle
    {
        public readonly int Rows, Cols; readonly float _tw, _tl; readonly Frame[] _rows;
        const float Hold = 0.55f;
        public BreakingTiles(float s, LevelData lv, float s0, int rows, int cols, float len) : base(ObstacleKind.Tiles, s, lv.At(s), rows * cols)
        {
            Rows = rows; Cols = cols; Reach = rows * len * 0.5f + 6f; St = new float[rows * cols];
            _tw = 2 * W / cols; _tl = len; _rows = new Frame[rows];
            for (int r = 0; r < rows; r++) _rows[r] = lv.At(s0 + (r + 0.5f) * len);
            for (int i = 0; i < Shapes.Length; i++)
            { Shapes[i].Kind = ShapeKind.Box; Shapes[i].Touch = Touch.Floor; Shapes[i].Half = new Vector3(_tw * 0.5f - 0.02f, 0.2f, _tl * 0.5f - 0.02f); }
        }
        float Drop(int i) { float d = St[i] - Hold; return d > 0 ? 0.5f * 22f * d * d : 0; }
        Vector3 Pos(int i) { int r = i / Cols, c = i % Cols; return _rows[r].At((c + 0.5f) * _tw - W, -0.2f) - Vector3.UnitY * Drop(i); }
        public override void Step(float t, float dt, in Ball b)
        {
            for (int i = 0; i < St.Length; i++)
            {
                if (St[i] > 0) St[i] += dt;
                Shapes[i].On = St[i] < Hold + 0.5f;
                if (Shapes[i].On) Shapes[i].Set(Pos(i), _rows[i / Cols].Rot);
            }
        }
        public override void OnTouch(int i, in Ball b) { if (St[i] <= 0) St[i] = 0.0001f; }
        public bool Cracked(int i) => St[i] > 0;
        public override void Parts(float t, List<Part> o)
        {
            for (int i = 0; i < St.Length; i++)
            {
                if (St[i] > Hold + 1.2f) continue;
                var p = Pos(i);
                if (St[i] > 0 && St[i] < Hold) p += _rows[i / Cols].R * (0.05f * M.Sin(St[i] * 70f));
                o.Add(new Part(MeshId.Tile, p, _rows[i / Cols].Rot, new Vector3(_tw - 0.08f, 0.4f, _tl - 0.08f), (St[i] > 0 ? 2 : 0) + ((i / Cols + i % Cols) & 1)));
            }
        }
    }

    /// <summary>Motorbikes that weave towards the player.</summary>
    public sealed class Boda : Obstacle
    {
        readonly Frame[] _path; readonly int _n; const float Range = 30f;
        public Boda(float s, LevelData lv, int n) : base(ObstacleKind.Boda, s, lv.At(s), n)
        {
            _n = n; St = new float[n]; Period = 5f; Reach = Range * 0.5f + 8f; _path = new Frame[(int)Range + 2];
            for (int i = 0; i < _path.Length; i++) _path[i] = lv.At(s - Range * 0.5f + i);
            for (int i = 0; i < n; i++) { Shapes[i].Kind = ShapeKind.Capsule; Shapes[i].R = 0.45f; Shapes[i].Half = new Vector3(0.65f, 0, 0); }
        }
        float Along(float t, int i) => (1 - M.Frac(t / Period + Phase + i / (float)_n)) * Range;
        float Weave(float along, int i) => (W - 0.8f) * M.Sin(along * 0.33f + i * M.PI + Phase * 6f);
        Vector3 Pos(float a, int i)
        {
            int k = (int)M.Clamp(a, 0, _path.Length - 1.01f);
            return Frame.Lerp(_path[k], _path[k + 1], a - k).At(Weave(a, i), 0);
        }
        void Pose(float t, int i, out Vector3 p, out Quaternion q, out float sc)
        {
            float a = Along(t, i); p = Pos(a, i);
            var d = M.Norm(Pos(M.Clamp(a - 0.3f, 0, Range), i) - Pos(M.Clamp(a + 0.3f, 0, Range), i));
            q = M.Basis(M.Norm(Vector3.Cross(F.U, d)), F.U, d);
            sc = M.Clamp01(M.Clamp(System.Math.Min(a, Range - a), 0, 2) / 2f);
        }
        static readonly Quaternion Turn = M.AxisAngle(Vector3.UnitY, -M.PI / 2);
        public override void Step(float t, float dt, in Ball b)
        {
            for (int i = 0; i < _n; i++)
            {
                Pose(t, i, out var p, out var q, out var sc);
                if (Along(t, i) > Range - 1 && !Shapes[i].On && TooNear(p, b)) St[i] = 1; else if (sc < .5f) St[i] = 0;
                Shapes[i].On = sc > 0.6f && St[i] == 0;
                if (!Shapes[i].On) Shapes[i].HasPrev = false; else Shapes[i].Set(p + F.U * 0.65f, M.Then(Turn, q));
            }
        }
        public override void Parts(float t, List<Part> o)
        { for (int i = 0; i < _n; i++) { if (St[i] > 0) continue; Pose(t, i, out var p, out var q, out var sc); if (sc > 0.02f) o.Add(new Part(MeshId.Boda, p, q, One * sc, i)); } }
    }

    /// <summary>A rope bridge that leans towards the ball.</summary>
    public sealed class TiltBridge : Obstacle
    {
        public readonly float Len;
        public float MaxTilt = 24f * M.Deg;
        public TiltBridge(float s, in Frame f, float len) : base(ObstacleKind.Bridge, s, f, 1)
        {
            Len = len; St = new float[2]; Reach = len * 0.5f + 8f;
            Shapes[0].Kind = ShapeKind.Box; Shapes[0].Touch = Touch.Floor; Shapes[0].Half = new Vector3(W, 0.25f, len * 0.5f);
        }
        void Pose(out Vector3 p, out Quaternion q)
        { q = M.Then(M.AxisAngle(Vector3.UnitZ, St[0]), F.Rot); p = F.P - M.Rot(q, Vector3.UnitY) * 0.25f; }
        public override void Step(float t, float dt, in Ball b)
        {
            var d = b.P - F.P; float z = Vector3.Dot(d, F.F), x = Vector3.Dot(d, F.R);
            float want = M.Abs(z) < Len * 0.5f && b.Grounded ? -M.Clamp(x / W, -1, 1) * MaxTilt : 0;
            St[1] += ((want - St[0]) * 16f - St[1] * 6f) * dt;
            St[0] += St[1] * dt;
            Pose(out var p, out var q); Shapes[0].Set(p, q);
        }
        public override void Parts(float t, List<Part> o) { Pose(out var p, out var q); o.Add(new Part(MeshId.Bridge, p, q, new Vector3(2 * W, 0.5f, Len))); }
    }

    /// <summary>A heavy snowball on a chain.</summary>
    public sealed class WreckingSnowball : Obstacle
    {
        const float H = 8f, Arm = 6.6f, Rad = 1.25f;
        public WreckingSnowball(float s, in Frame f) : base(ObstacleKind.Snowball, s, f, 1)
        { Period = 4f; Shapes[0].Kind = ShapeKind.Sphere; Shapes[0].R = Rad; }
        public override bool Posts => true;
        float Angle(float t) => 48f * M.Deg * M.Sin((t / Period + Phase) * 2 * M.PI);
        public override void Step(float t, float dt, in Ball b)
        { float a = Angle(t); Shapes[0].Set(F.At(M.Sin(a) * Arm, H - M.Cos(a) * Arm), F.Rot); }
        public override void Parts(float t, List<Part> o)
        {
            Gantry(H, o); float a = Angle(t); var q = M.Then(M.AxisAngle(Vector3.UnitZ, a), F.Rot);
            o.Add(new Part(MeshId.Chain, F.At(M.Sin(a) * Arm * .5f, H - M.Cos(a) * Arm * .5f), q, new Vector3(1, Arm, 1)));
            o.Add(new Part(MeshId.Snowball, F.At(M.Sin(a) * Arm, H - M.Cos(a) * Arm), q, One * Rad));
        }
    }

    /// <summary>Two mountain plants that open and close their leaves over the track.</summary>
    public sealed class Lobelia : Obstacle
    {
        const float Shut = 0.75f; readonly float _open;
        public Lobelia(float s, in Frame f) : base(ObstacleKind.Lobelia, s, f, 2)
        {
            Period = 3.6f; _open = W * 0.95f;   // the ball may go a little way in between the tips of the leaves
            for (int i = 0; i < 2; i++) Shapes[i].Kind = ShapeKind.Sphere;
        }
        float K(float t, int i)
        { float c = M.Frac(t / Period + Phase + i * 0.5f); return c < 0.45f ? 0 : c < 0.6f ? M.Smooth((c - 0.45f) / 0.15f) : c < 0.8f ? 1 : 1 - M.Smooth((c - 0.8f) / 0.2f); }
        Vector3 Base(int i) => F.At((i == 0 ? -1 : 1) * (W - 0.2f), 0, (i == 0 ? -1.6f : 1.6f));
        public override void Step(float t, float dt, in Ball b)
        { for (int i = 0; i < 2; i++) { Shapes[i].R = M.Lerp(Shut, _open - .5f, K(t, i)); Shapes[i].Set(Base(i) + F.U * 0.5f, F.Rot); } }
        public override void Parts(float t, List<Part> o)
        {
            for (int i = 0; i < 2; i++)
            {
                var p = Base(i); float k = K(t, i), len = M.Lerp(Shut, _open, k);
                o.Add(new Part(MeshId.LobeliaCore, p, F.Rot, One));
                for (int j = 0; j < 10; j++)
                {
                    float yaw = j * 2 * M.PI / 10, lift = M.Lerp(72f, 12f, k) * M.Deg;
                    var q = M.Then(M.Then(M.AxisAngle(Vector3.UnitX, -lift), M.AxisAngle(Vector3.UnitY, yaw)), F.Rot);
                    o.Add(new Part(MeshId.Leaf, p + F.U * 0.35f, q, new Vector3(1, 1, len + 0.2f)));
                }
            }
        }
    }

    /// <summary>A springy drum skin across the track. It throws the ball exactly as far as the gap behind it needs.</summary>
    public sealed class Spring : Obstacle
    {
        /// <summary>Speed forward and up that the ball leaves with.</summary>
        public readonly float Out, Up;
        public Spring(float s, in Frame f, float far, float up) : base(ObstacleKind.Spring, s, f, 1)
        { Up = up; Out = far; St = new float[1]; Shapes[0].Kind = ShapeKind.Box; Shapes[0].Touch = Touch.Launch; Shapes[0].Half = new Vector3(W - .1f, .12f, 1.1f); }
        public override void Step(float t, float dt, in Ball b) { if (St[0] > 0) St[0] -= dt; Shapes[0].Set(F.At(0, .06f), F.Rot); }
        public override void OnTouch(int i, in Ball b) => St[0] = .5f;
        public override void Parts(float t, List<Part> o)
        { float k = St[0] > 0 ? M.Sin(St[0] / .5f * M.PI * 3) * St[0] * 1.1f : .06f * M.Sin(t * 5); o.Add(new Part(MeshId.Spring, F.P, F.Rot, new Vector3(W - .15f, 1 + k, 1))); }
    }

    /// <summary>Bright arrows on the track that make the ball fast.</summary>
    public sealed class Dash : Obstacle
    {
        public Dash(float s, in Frame f) : base(ObstacleKind.Dash, s, f, 1)
        { Shapes[0].Kind = ShapeKind.Box; Shapes[0].Touch = Touch.Dash; Shapes[0].Half = new Vector3(W * .62f, .5f, 1.6f); }
        public override void Step(float t, float dt, in Ball b) => Shapes[0].Set(F.At(0, .3f), F.Rot);
        public override void Parts(float t, List<Part> o)
        { for (int i = 0; i < 3; i++) { float k = M.Frac(t * 1.6f - i / 3f); o.Add(new Part(MeshId.Dash, F.At(0, .03f, i * 1.25f - 1.25f), F.Rot, new Vector3(W * .62f, 1, 1 + .16f * (1 - k)), k < .34f ? 1 : 0)); } }
    }

    /// <summary>Hot springs in the track. They bubble first, then a column of water shoots up.</summary>
    public sealed class Geyser : Obstacle
    {
        readonly float[] _x, _z; const float Warn = .38f, Up = .58f, Stay = .82f;
        public Geyser(float s, in Frame f, int n) : base(ObstacleKind.Geyser, s, f, n)
        {
            _x = new float[n]; _z = new float[n]; for (int i = 0; i < n; i++)
            { _x[i] = n == 1 ? 0 : (i / (n - 1f) * 2 - 1) * W * .56f; _z[i] = (i & 1) * 1.6f; Shapes[i].Kind = ShapeKind.Capsule; Shapes[i].R = .62f; Shapes[i].Half = new Vector3(1.5f, 0, 0); }
        }
        static readonly Quaternion Stand = M.AxisAngle(Vector3.UnitZ, M.PI / 2);
        float C(float t, int i) => M.Frac(t / Period + Phase + (i & 1) * .5f);
        public override void Step(float t, float dt, in Ball b)
        {
            for (int i = 0; i < Shapes.Length; i++) { float c = C(t, i); bool on = c > Up - .06f && c < Stay; Shapes[i].On = on; Shapes[i].R = .62f * M.Clamp01((c - Up + .06f) / .06f);   /* it grows with the water, so a ball on top of it is pushed away and not moved at once */ if (!on) Shapes[i].HasPrev = false; else Shapes[i].Set(F.At(_x[i], 1.2f, _z[i]), M.Then(Stand, F.Rot)); }
        }
        public override void Parts(float t, List<Part> o)
        {
            for (int i = 0; i < Shapes.Length; i++)
            {
                float c = C(t, i); var p = F.At(_x[i], 0, _z[i]); o.Add(new Part(MeshId.Vent, p, F.Rot, One)); float h = c < Warn ? 0 : c < Up - .06f ? .10f + .06f * M.Sin(t * 26) : c < Up ? M.Lerp(.15f, 1, (c - Up + .06f) / .06f) : c < Stay ? 1 + .05f * M.Sin(t * 19) : 1 - M.Smooth((c - Stay) / .1f);
                if (h > .02f) o.Add(new Part(MeshId.Water, p, M.Then(M.AxisAngle(Vector3.UnitY, t * 5 + i), F.Rot), new Vector3(M.Lerp(.75f, 1, h), h, M.Lerp(.75f, 1, h))));
            }
        }
    }

    /// <summary>Tree trunks that roll towards the player. Each one leaves the other side of the track free.</summary>
    public sealed class Logs : Obstacle
    {
        readonly Frame[] _path; readonly int _n; const float Range = 36f, Rad = .55f;
        public Logs(float s, LevelData lv, int n) : base(ObstacleKind.Log, s, lv.At(s), n)
        {
            _n = n; St = new float[n]; Reach = Range * .5f + 8; _path = new Frame[(int)Range + 2]; for (int i = 0; i < _path.Length; i++) _path[i] = lv.At(s - Range * .5f + i);
            for (int i = 0; i < n; i++) { Shapes[i].Kind = ShapeKind.Capsule; Shapes[i].R = Rad; Shapes[i].Half = new Vector3(W * .42f, 0, 0); }
        }
        float Along(float t, int i) => (1 - M.Frac(t / Period + Phase + i / (float)_n)) * Range;
        void Pose(float t, int i, out Vector3 p, out Quaternion q, out float sc)
        {
            float a = Along(t, i); int k = (int)M.Clamp(a, 0, _path.Length - 1.01f); var f = Frame.Lerp(_path[k], _path[k + 1], a - k); float side = (i & 1) == 0 ? Side : -Side;
            p = f.At(side * f.W * .46f, Rad + .1f * M.Abs(M.Sin(a * 1.3f + i))); q = M.Then(M.AxisAngle(Vector3.UnitX, a / Rad), f.Rot); sc = M.Clamp01(System.Math.Min(a, Range - a) / 2);
        }
        public override void Step(float t, float dt, in Ball b)
        { for (int i = 0; i < _n; i++) { Pose(t, i, out var p, out var q, out var sc); if (Along(t, i) > Range - 1 && !Shapes[i].On && TooNear(p, b)) St[i] = 1; else if (sc < .5f) St[i] = 0; Shapes[i].On = sc > .6f && St[i] == 0; if (!Shapes[i].On) Shapes[i].HasPrev = false; else Shapes[i].Set(p, q); } }
        public override void Parts(float t, List<Part> o)
        { for (int i = 0; i < _n; i++) { if (St[i] > 0) continue; Pose(t, i, out var p, out var q, out var sc); if (sc > .02f) o.Add(new Part(MeshId.Log, p, q, new Vector3(W * .92f, 1, 1) * sc)); } }
    }

    /// <summary>Two big shields side by side. While one is down, the other is up, so one way is always open.</summary>
    public sealed class ShieldGate : Obstacle
    {
        public ShieldGate(float s, in Frame f) : base(ObstacleKind.Gate, s, f, 2)
        { for (int i = 0; i < 2; i++) { Shapes[i].Kind = ShapeKind.Box; Shapes[i].Half = new Vector3(W * .49f, 1.1f, .22f); } }
        public override bool Posts => true;
        float Down(float t, int i) { float c = M.Frac(t / Period + Phase + i * .5f); return c < .42f ? 1 : c < .5f ? 1 - M.Smooth((c - .42f) / .08f) : c < .92f ? 0 : M.Smooth((c - .92f) / .08f); }
        Vector3 Pos(float t, int i) => F.At((i * 2 - 1) * W * .5f, M.Lerp(3.9f, 1.15f, Down(t, i)));
        public override void Step(float t, float dt, in Ball b) { for (int i = 0; i < 2; i++) Shapes[i].Set(Pos(t, i), F.Rot); }
        public override void Parts(float t, List<Part> o) { Gantry(5.6f, o); for (int i = 0; i < 2; i++) o.Add(new Part(MeshId.Gate, Pos(t, i), F.Rot, new Vector3(W * .98f, 2.2f, 1), i)); }
    }

    /// <summary>Clay pots in a stack. They do no harm: the ball crashes through and they fly, bounce and tumble.</summary>
    public sealed class Pots : Obstacle
    {
        // What St holds for each pot: 0 loose or not, 1 place, 4 speed, 7 turn, 11 place along the track, 12 how long it lies still.
        const int K = 13; const float Rad = .42f, Still = .4f; float _now; readonly Vector3[] _home; readonly LevelData _lv;
        /// <summary>How heavy a pot is next to the ball.</summary>
        const float Weight = .05f;
        public Pots(float s, LevelData lv, in Frame f, int wide) : base(ObstacleKind.Pots, s, f, wide * (wide + 1) / 2)
        {
            _lv = lv; _home = new Vector3[Shapes.Length]; int n = 0; for (int row = 0; row < wide; row++) for (int i = 0; i < wide - row; i++) _home[n++] = f.At((i - (wide - row - 1) * .5f) * .92f, Rad + row * .8f);
            St = new float[Shapes.Length * K]; for (int i = 0; i < Shapes.Length; i++) { Shapes[i].Kind = ShapeKind.Sphere; Shapes[i].R = Rad; Shapes[i].Touch = Touch.Loose; } Reach = 60;   // pots can roll far ahead of the ball
        }
        Vector3 Get(int i, int k) => new Vector3(St[i * K + k], St[i * K + k + 1], St[i * K + k + 2]);
        void Put(int i, int k, Vector3 v) { St[i * K + k] = v.X; St[i * K + k + 1] = v.Y; St[i * K + k + 2] = v.Z; }
        Quaternion Turned(int i) => new Quaternion(St[i * K + 7], St[i * K + 8], St[i * K + 9], St[i * K + 10]);
        void Turned(int i, Quaternion q) { St[i * K + 7] = q.X; St[i * K + 8] = q.Y; St[i * K + 9] = q.Z; St[i * K + 10] = q.W; }

        /// <summary>The ball runs into a pot. n points from the pot to the ball. The stack comes loose, the pot is thrown, and the ball hardly feels it. Returns how hard the hit was.</summary>
        public float Knock(int i, ref Ball b, Vector3 n, float depth)
        {
            if (St[i * K] == 0) for (int j = 0; j < Shapes.Length; j++) { St[j * K] = 1; Put(j, 1, _home[j]); Turned(j, F.Rot); St[j * K + 11] = S; }
            Put(i, 1, Get(i, 1) - n * depth); var v = Get(i, 4); float hit = -Vector3.Dot(b.V - v, n); if (hit <= 0) return 0;
            float push = hit * 1.35f / (1 + Weight); Put(i, 4, v - n * push + Vector3.UnitY * System.Math.Min(3.5f, hit * .24f)); St[i * K + 12] = 0; b.V += new Vector3(n.X, 0, n.Z) * (push * Weight); return hit;
        }
        public override void Step(float t, float dt, in Ball b)
        {
            _now = t; for (int i = 0; i < Shapes.Length; i++)
            {
                if (St[i * K] == 0) { Shapes[i].On = true; Shapes[i].Set(_home[i], F.Rot); continue; }
                if (_lv.Thinking) { Shapes[i].On = false; continue; }
                Shapes[i].On = true; if (St[i * K + 12] < Still) Fly(i, dt); Shapes[i].Set(Get(i, 1), Turned(i));
            }
        }
        /// <summary>A loose pot falls, bounces and rolls on the track, over its edge, on the land below and into the other pots.</summary>
        void Fly(int i, float dt)
        {
            Vector3 p = Get(i, 1), v = Get(i, 4); v.Y -= 26 * dt; p += v * dt; bool on = _lv.TouchTrack(p, Rad, ref St[i * K + 11], out var n, out float depth); float grip = .9f;
            if (!on && _lv.Ground != null)
            {
                float g = _lv.Ground(p.X, p.Z), w = _lv.Water != null ? _lv.Water(p.X, p.Z) : -1e9f;
                if (w > g && p.Y < w) { v *= M.Exp(-dt * 3); v.Y += (26 + (w - .1f - p.Y) * 30) * dt; } else if (p.Y < g + Rad) { on = true; n = Vector3.UnitY; depth = g + Rad - p.Y; grip = 2.2f; }
            }
            if (on) { p += n * depth; float vn = Vector3.Dot(v, n); if (vn < 0) v -= n * (vn * (vn < -1.5f ? 1.38f : 1)); v *= M.Exp(-dt * grip); }
            for (int j = 0; j < Shapes.Length; j++)
            {
                if (j == i) continue; var o = Get(j, 1); var d = p - o; float l = d.LengthSquared(); if (l > 4 * Rad * Rad || l < 1e-6f) continue; l = M.Sqrt(l); d /= l; float over = (2 * Rad - l) * .5f; p += d * over; Put(j, 1, o - d * over);
                var u = Get(j, 4); float w = Vector3.Dot(v - u, d); if (w < 0) { v -= d * (w * .65f); Put(j, 4, u + d * (w * .65f)); if (w < -.5f) St[j * K + 12] = 0; } if (over > .01f) St[j * K + 12] = System.Math.Min(St[j * K + 12], Still * .5f);
            }
            var om = Vector3.Cross(on ? n : Vector3.UnitY, v) / Rad; float turn = om.Length(); if (turn > .01f) Turned(i, Quaternion.Normalize(M.AxisAngle(om / turn, System.Math.Min(turn, 20) * dt) * Turned(i)));   // faster than this only flickers
            St[i * K + 12] = (on && v.LengthSquared() < .12f) || p.Y < F.P.Y - 60 ? St[i * K + 12] + dt : 0; Put(i, 1, p); Put(i, 4, v);
        }
        public override void Parts(float t, List<Part> o) { float back = M.Clamp(t - _now, -Sim.Dt, 0); for (int i = 0; i < Shapes.Length; i++) { bool loose = St[i * K] > 0; o.Add(new Part(MeshId.Pot, loose ? Get(i, 1) + (St[i * K + 12] < Still ? Get(i, 4) * back : Vector3.Zero) : _home[i], loose ? Turned(i) : F.Rot, One, i % 3)); } }
    }

    /// <summary>A wall with small holes in it. Only the tiny ball fits through.</summary>
    public sealed class HoleWall : Obstacle
    {
        public const float Half = .62f, High = .95f, Top = 1.9f, Thick = .3f; public readonly float[] X;
        public HoleWall(float s, in Frame f, float[] x) : base(ObstacleKind.Holes, s, f, x.Length + 2)
        {
            X = x; for (int i = 0; i < Shapes.Length; i++) { Shapes[i].Kind = ShapeKind.Box; Span(i, out float a, out float b); Shapes[i].Half = i > X.Length ? new Vector3(W + .35f, (Top - High) * .5f, Thick) : new Vector3((b - a) * .5f, High * .5f, Thick); }
        }
        /// <summary>From where to where one piece of the wall goes. The last one lies on top of the others.</summary>
        void Span(int i, out float a, out float b) { a = i == 0 || i > X.Length ? -W - .35f : X[i - 1] + Half; b = i >= X.Length ? W + .35f : X[i] - Half; }
        public override void Step(float t, float dt, in Ball ball) { for (int i = 0; i < Shapes.Length; i++) { Span(i, out float a, out float b); Shapes[i].Set(F.At((a + b) * .5f, i > X.Length ? (High + Top) * .5f : High * .5f), F.Rot); } }
        public override void Parts(float t, List<Part> o)
        {
            for (int i = 0; i < Shapes.Length; i++) { Span(i, out float a, out float b); bool top = i > X.Length; o.Add(new Part(MeshId.HoleWall, F.At((a + b) * .5f, top ? (High + Top) * .5f : High * .5f), F.Rot, new Vector3(b - a, top ? Top - High : High, Thick * 2), top ? 1 : 0)); }
            foreach (float x in X) o.Add(new Part(MeshId.HoleWall, F.At(x, 0), F.Rot, One, 2));
        }
    }

    /// <summary>A pole with thorns that stands in the way of the balloon.</summary>
    public sealed class Thorn : Obstacle
    {
        readonly float _x;
        /// <summary>The side with more room: 1 is right, -1 is left.</summary>
        public float Free => _x > 0 ? -1 : 1;
        public Thorn(float s, in Frame f, float x) : base(ObstacleKind.Thorn, s, f, 1) { _x = x; Shapes[0].Kind = ShapeKind.Capsule; Shapes[0].R = .4f; Shapes[0].Half = new Vector3(5, 0, 0); }
        static readonly Quaternion Stand = M.AxisAngle(Vector3.UnitZ, M.PI / 2);
        public override void Step(float t, float dt, in Ball b) => Shapes[0].Set(F.At(_x, -.4f), M.Then(Stand, F.Rot));
        public override void Parts(float t, List<Part> o) => o.Add(new Part(MeshId.Thorn, F.At(_x, -.4f), M.Then(M.AxisAngle(Vector3.UnitZ, .03f * M.Sin(t * 1.3f + S)), F.Rot), One));
    }
}
