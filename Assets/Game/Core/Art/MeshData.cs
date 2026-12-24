using System;
using System.Collections.Generic;
using System.Numerics;

namespace BallGame.Core
{
    /// <summary>The painted patterns in surfaces.png, from top to bottom.</summary>
    public enum Surf { Paint, Planks, Grass, Leaf, Rock, Thatch, Cloth, Metal }

    /// <summary>A mesh with one colour per vertex. Faces are clockwise when seen from outside, as Unity expects.</summary>
    public sealed class MeshData
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Vector3> N = new List<Vector3>();
        /// <summary>Colours as 0xRRGGBB.</summary>
        public readonly List<int> C = new List<int>();
        public readonly List<int> T = new List<int>();
        /// <summary>Place on the surface pattern. One unit is one repeat, about two metres.</summary>
        public readonly List<Vector2> U = new List<Vector2>();
        /// <summary>Surface number times 32, plus how much the corner sways in the wind (0 to 31).</summary>
        public readonly List<byte> A = new List<byte>();
        /// <summary>Surface and sway for everything that is added next.</summary>
        public Surf Surf = Surf.Paint; public int Sway;
        public MeshData Skin(Surf s, int sway = 0) { Surf = s; Sway = sway; return this; }

        /// <summary>Sway 1 does not move. It means that the surface shines by itself, like a lit window.</summary>
        public const int Glow = 1;

        Matrix4x4 _m = Matrix4x4.Identity; readonly Stack<Matrix4x4> _st = new Stack<Matrix4x4>();
        public MeshData Push() { _st.Push(_m); return this; }
        public MeshData Pop() { _m = _st.Pop(); return this; }
        public MeshData Move(float x, float y, float z) { _m = Matrix4x4.CreateTranslation(x, y, z) * _m; return this; }
        public MeshData Turn(float xDeg, float yDeg, float zDeg)
        { _m = Matrix4x4.CreateRotationZ(zDeg * M.Deg) * Matrix4x4.CreateRotationX(xDeg * M.Deg) * Matrix4x4.CreateRotationY(yDeg * M.Deg) * _m; return this; }
        public MeshData Size(float x, float y, float z) { _m = Matrix4x4.CreateScale(x, y, z) * _m; return this; }
        public MeshData Size(float s) => Size(s, s, s);

        int Vert(Vector3 p, Vector3 n, int c)
        {
            Matrix4x4.Invert(_m, out var inv);
            var q = Vector3.Transform(p, _m); var w = M.Norm(Vector3.TransformNormal(n, Matrix4x4.Transpose(inv))); float ax = M.Abs(w.X), ay = M.Abs(w.Y), az = M.Abs(w.Z);
            return Raw(q, w, c, (ay >= ax && ay >= az ? new Vector2(q.X, q.Z) : ax >= az ? new Vector2(q.Z, q.Y) : new Vector2(q.X, q.Y)) * .5f);
        }
        /// <summary>Adds a corner exactly as given, without the current place and turn.</summary>
        public int Raw(Vector3 p, Vector3 n, int c, Vector2 u, int sway = -1)
        { V.Add(p); N.Add(n); C.Add(c); U.Add(u); A.Add((byte)((int)Surf * 32 + (sway < 0 ? Sway : sway))); return V.Count - 1; }
        /// <summary>A flat four-sided face with its own place on the pattern. No place and turn.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int col, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            var n = Vector3.Cross(b - a, c - a); if (n.LengthSquared() < 1e-9f) n = Vector3.Cross(c - a, d - a); n = M.Norm(n);
            int i = Raw(a, n, col, ua), j = Raw(b, n, col, ub), k = Raw(c, n, col, uc), l = Raw(d, n, col, ud); T.AddRange(new[] { i, j, k, i, k, l });
        }
        bool Flip => _m.GetDeterminant() < 0;
        void Tri(int a, int b, int c) { T.Add(a); if (Flip) { T.Add(c); T.Add(b); } else { T.Add(b); T.Add(c); } }

        /// <summary>A flat triangle with its own normal, clockwise from outside.</summary>
        public void Face(Vector3 a, Vector3 b, Vector3 c, int col)
        { var n = M.Norm(Vector3.Cross(b - a, c - a)); Tri(Vert(a, n, col), Vert(b, n, col), Vert(c, n, col)); }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int col)
        {
            var n = Vector3.Cross(b - a, c - a); if (n.LengthSquared() < 1e-9f) n = Vector3.Cross(c - a, d - a); n = M.Norm(n);
            int i = Vert(a, n, col), j = Vert(b, n, col), k = Vert(c, n, col), l = Vert(d, n, col); Tri(i, j, k); Tri(i, k, l);
        }

        /// <summary>A box with softened edges, centred on the origin.</summary>
        public MeshData Box(float sx, float sy, float sz, int c, float bevel = 0.06f, int top = -1)
        {
            float x = sx / 2, y = sy / 2, z = sz / 2, b = Math.Min(bevel, Math.Min(x, Math.Min(y, z)) * 0.9f); if (top < 0) top = c;
            if (b <= 0.001f)
            {
                Quad(new Vector3(-x, y, -z), new Vector3(-x, y, z), new Vector3(x, y, z), new Vector3(x, y, -z), top);
                Quad(new Vector3(-x, -y, z), new Vector3(-x, -y, -z), new Vector3(x, -y, -z), new Vector3(x, -y, z), c);
                Quad(new Vector3(-x, -y, -z), new Vector3(-x, y, -z), new Vector3(x, y, -z), new Vector3(x, -y, -z), c);
                Quad(new Vector3(x, -y, z), new Vector3(x, y, z), new Vector3(-x, y, z), new Vector3(-x, -y, z), c);
                Quad(new Vector3(-x, -y, z), new Vector3(-x, y, z), new Vector3(-x, y, -z), new Vector3(-x, -y, -z), c);
                Quad(new Vector3(x, -y, -z), new Vector3(x, y, -z), new Vector3(x, y, z), new Vector3(x, -y, z), c);
                return this;
            }
            // Six faces, twelve edges and eight corners.
            var axes = new[] { Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ }; var h = new Vector3(x, y, z); var inner = new Vector3(x - b, y - b, z - b);
            for (int a = 0; a < 3; a++) for (int s = -1; s <= 1; s += 2)
            {
                Vector3 n = axes[a] * s, u = axes[(a + 1) % 3], v = axes[(a + 2) % 3]; float d = Dot1(h, a), du = Dot1(inner, (a + 1) % 3), dv = Dot1(inner, (a + 2) % 3); int col = a == 1 && s > 0 ? top : c;
                Vector3 p0 = n * d - u * du - v * dv, p1 = n * d + u * du - v * dv, p2 = n * d + u * du + v * dv, p3 = n * d - u * du + v * dv;
                if (s > 0) Quad(p0, p1, p2, p3, col); else Quad(p0, p3, p2, p1, col);
                for (int s2 = -1; s2 <= 1; s2 += 2)
                {
                    // Edge between this axis and the next one.
                    Vector3 m = u * s2; float dm = Dot1(h, (a + 1) % 3);
                    Vector3 e0 = n * d + m * du - v * dv, e1 = n * d + m * du + v * dv, e2 = n * Dot1(inner, a) + m * dm + v * dv, e3 = n * Dot1(inner, a) + m * dm - v * dv; int ec = (a == 1 && s > 0) || (a == 0 && s2 > 0) ? top : c;
                    if (s * s2 > 0) Quad(e3, e2, e1, e0, ec); else Quad(e0, e1, e2, e3, ec);
                }
            }
            for (int i = 0; i < 8; i++)
            {
                var s = new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1);
                Vector3 p = new Vector3(s.X * x, s.Y * inner.Y, s.Z * inner.Z), q = new Vector3(s.X * inner.X, s.Y * y, s.Z * inner.Z), r = new Vector3(s.X * inner.X, s.Y * inner.Y, s.Z * z); int cc = s.Y > 0 ? top : c;
                if (s.X * s.Y * s.Z > 0) Face(p, q, r, cc); else Face(p, r, q, cc);
            }
            return this;
        }
        static float Dot1(Vector3 v, int a) => a == 0 ? v.X : a == 1 ? v.Y : v.Z;

        /// <summary>Spins an outline (radius, height) around the Y axis. col picks the colour for each ring and side.</summary>
        public MeshData Lathe(Vector2[] prof, int sides, Func<int, int, int> col, bool smooth = true)
        {
            for (int i = 0; i < prof.Length - 1; i++)
            {
                Vector2 a = prof[i], b = prof[i + 1]; var d = b - a; if (d.LengthSquared() < 1e-9f) continue;
                Vector2 Nrm(int k)
                {
                    if (!smooth) return N2(d);
                    var n = Vector2.Zero; if (k > 0) { var e = prof[k] - prof[k - 1]; if (Vector2.Dot(N2(e), N2(d)) > 0.5f) n += N2(e); }
                    if (k < prof.Length - 1) { var e = prof[k + 1] - prof[k]; if (Vector2.Dot(N2(e), N2(d)) > 0.5f) n += N2(e); }
                    return n == Vector2.Zero ? N2(d) : Vector2.Normalize(n);
                }
                Vector2 na = Nrm(i), nb = Nrm(i + 1);
                for (int s = 0; s < sides; s++)
                {
                    float t0 = s * 2 * M.PI / sides, t1 = (s + 1) * 2 * M.PI / sides, tm = (t0 + t1) / 2; int c = col(i, s);
                    Vector3 P(Vector2 p, float t) => new Vector3(p.X * M.Cos(t), p.Y, p.X * M.Sin(t));
                    Vector3 Q(Vector2 n, float t) { if (!smooth) t = tm; return new Vector3(n.X * M.Cos(t), n.Y, n.X * M.Sin(t)); }
                    int v0 = Vert(P(a, t0), Q(na, t0), c), v1 = Vert(P(b, t0), Q(nb, t0), c), v2 = Vert(P(b, t1), Q(nb, t1), c), v3 = Vert(P(a, t1), Q(na, t1), c);
                    if (b.X > 1e-4f) Tri(v0, v1, v2); if (a.X > 1e-4f) Tri(v0, v2, v3);
                }
            }
            return this;
        }
        static Vector2 N2(Vector2 d) => Vector2.Normalize(new Vector2(d.Y, -d.X));

        /// <summary>A cylinder or cone standing on y = 0.</summary>
        public MeshData Cyl(float r0, float r1, float h, int c, int sides = 10, int top = -1)
        {
            int t = top < 0 ? c : top;
            return Lathe(new[] { new Vector2(0, 0), new Vector2(r0, 0), new Vector2(r1, h), new Vector2(0, h) }, sides, (i, s) => i == 2 ? t : c);
        }
        public MeshData Ball(float r, int c, int seg = 10) => Ball(r, seg, (i, s) => c);
        public MeshData Ball(float r, int seg, Func<int, int, int> col)
        {
            int rings = Math.Max(4, seg / 2 + 1); var p = new Vector2[rings + 1];
            for (int i = 0; i <= rings; i++) { float a = -M.PI / 2 + M.PI * i / rings; p[i] = new Vector2(i == 0 || i == rings ? 0 : r * M.Cos(a), r * M.Sin(a)); }
            return Lathe(p, seg, col);
        }
        /// <summary>A capsule standing on Y, centred on the origin.</summary>
        public MeshData Pill(float r, float half, int c, int seg = 10)
        {
            const int k = 4; var p = new List<Vector2>();
            for (int i = 0; i <= k; i++) { float a = -M.PI / 2 + M.PI / 2 * i / k; p.Add(new Vector2(i == 0 ? 0 : r * M.Cos(a), -half + r * M.Sin(a))); }
            for (int i = 0; i <= k; i++) { float a = M.PI / 2 * i / k; p.Add(new Vector2(i == k ? 0 : r * M.Cos(a), half + r * M.Sin(a))); }
            return Lathe(p.ToArray(), seg, (i, s) => c);
        }
        /// <summary>A ring lying flat around Y.</summary>
        public MeshData Ring(float R, float r, int c, int seg = 16, int tube = 6)
        {
            var p = new Vector2[tube + 1]; for (int i = 0; i <= tube; i++) { float a = 2 * M.PI * i / tube; p[i] = new Vector2(R + r * M.Cos(a), r * M.Sin(a)); }
            return Lathe(p, seg, (i, s) => c);
        }
        /// <summary>Copies another mesh into this one at the current place.</summary>
        public MeshData Add(MeshData o)
        {
            int b = V.Count; Matrix4x4.Invert(_m, out var inv); var nm = Matrix4x4.Transpose(inv); bool fl = Flip;
            for (int i = 0; i < o.V.Count; i++) { V.Add(Vector3.Transform(o.V[i], _m)); N.Add(M.Norm(Vector3.TransformNormal(o.N[i], nm))); C.Add(o.C[i]); U.Add(o.U[i]); A.Add(o.A[i]); }
            for (int i = 0; i < o.T.Count; i += 3) { T.Add(b + o.T[i]); T.Add(b + o.T[fl ? i + 2 : i + 1]); T.Add(b + o.T[fl ? i + 1 : i + 2]); }
            return this;
        }
        /// <summary>Removes the corners that no face uses.</summary>
        public void Compact()
        {
            var to = new int[V.Count]; for (int i = 0; i < T.Count; i++) to[T[i]] = 1; int n = 0;
            for (int i = 0; i < to.Length; i++) { if (to[i] == 0) continue; V[n] = V[i]; N[n] = N[i]; C[n] = C[i]; U[n] = U[i]; A[n] = A[i]; to[i] = n++; }
            int cut = V.Count - n; V.RemoveRange(n, cut); N.RemoveRange(n, cut); C.RemoveRange(n, cut); U.RemoveRange(n, cut); A.RemoveRange(n, cut); for (int i = 0; i < T.Count; i++) T[i] = to[T[i]];
        }
        /// <summary>A lighter copy for things far away: corners that are close together and face the same way become one.</summary>
        public MeshData Coarse(float cell)
        {
            var to = new int[V.Count]; var o = new MeshData(); var seen = new Dictionary<(int, int, int, int, int), int>(); var many = new List<int>(); var col = new List<Vector3>();
            for (int i = 0; i < V.Count; i++)
            {
                var v = V[i]; var n = N[i]; float ax = M.Abs(n.X), ay = M.Abs(n.Y), az = M.Abs(n.Z); int face = ay >= ax && ay >= az ? (n.Y > 0 ? 0 : 1) : ax >= az ? (n.X > 0 ? 2 : 3) : n.Z > 0 ? 4 : 5;
                var key = ((int)Math.Floor(v.X / cell), (int)Math.Floor(v.Y / cell), (int)Math.Floor(v.Z / cell), face, (int)A[i]); var c = new Vector3((C[i] >> 16) & 255, (C[i] >> 8) & 255, C[i] & 255);
                if (!seen.TryGetValue(key, out int k)) { seen[key] = k = o.V.Count; o.V.Add(v); o.N.Add(n); o.U.Add(U[i]); o.A.Add(A[i]); o.C.Add(0); col.Add(c); many.Add(1); }
                else { o.V[k] += v; o.N[k] += n; o.U[k] += U[i]; col[k] += c; many[k]++; }
                to[i] = k;
            }
            for (int k = 0; k < many.Count; k++) { float f = 1f / many[k]; o.V[k] *= f; o.U[k] *= f; o.N[k] = M.Norm(o.N[k]); var c = col[k] * f; o.C[k] = ((int)c.X << 16) | ((int)c.Y << 8) | (int)c.Z; }
            // Corners in the same place that face different ways must also meet, or the skin would tear.
            var spot = new Dictionary<(int, int, int), (Vector3 P, int N)>(); (int, int, int) At(int i) => ((int)Math.Floor(V[i].X / cell), (int)Math.Floor(V[i].Y / cell), (int)Math.Floor(V[i].Z / cell));
            for (int i = 0; i < V.Count; i++) { var a = At(i); spot.TryGetValue(a, out var q); spot[a] = (q.P + V[i], q.N + 1); }
            for (int i = 0; i < V.Count; i++) { var q = spot[At(i)]; o.V[to[i]] = q.P / q.N; }
            var used = new HashSet<(int, int, int)>();
            for (int i = 0; i < T.Count; i += 3)
            {
                int a = to[T[i]], b = to[T[i + 1]], c = to[T[i + 2]]; if (a == b || b == c || a == c) continue; var g = Vector3.Cross(o.V[b] - o.V[a], o.V[c] - o.V[a]); if (g.LengthSquared() < 1e-9f) continue;
                var was = Vector3.Cross(V[T[i + 1]] - V[T[i]], V[T[i + 2]] - V[T[i]]); if (Vector3.Dot(g, was) < 0) continue; // folded over
                int lo = Math.Min(a, Math.Min(b, c)); var key = lo == a ? (a, b, c) : lo == b ? (b, c, a) : (c, a, b); if (used.Add(key)) { o.T.Add(a); o.T.Add(b); o.T.Add(c); }
            }
            return o;
        }
        public MeshData Add(MeshData o, Vector3 p, Quaternion q, float s) => Add(o, p, q, new Vector3(s, s, s));
        public MeshData Add(MeshData o, Vector3 p, Quaternion q, Vector3 s)
        { Push(); _m = Matrix4x4.CreateScale(s) * Matrix4x4.CreateFromQuaternion(q) * Matrix4x4.CreateTranslation(p) * _m; Add(o); return Pop(); }
    }

    public static class Col
    {
        public static int Mix(int a, int b, float t)
        {
            int r = (int)M.Lerp((a >> 16) & 255, (b >> 16) & 255, t), g = (int)M.Lerp((a >> 8) & 255, (b >> 8) & 255, t), l = (int)M.Lerp(a & 255, b & 255, t);
            return (r << 16) | (g << 8) | l;
        }
        public static int Times(int a, int b) => ((a >> 16 & 255) * (b >> 16 & 255) / 255 << 16) | ((a >> 8 & 255) * (b >> 8 & 255) / 255 << 8) | ((a & 255) * (b & 255) / 255);
        public static int Dark(int c, float t = 0.25f) => Mix(c, 0x2A0C14, t);
        public static int Light(int c, float t = 0.25f) => Mix(c, 0xFFFFFF, t);
    }
}
