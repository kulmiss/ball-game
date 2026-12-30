using System;
using System.Collections.Generic;
using System.Numerics;

namespace BallGame.Core
{
    /// <summary>Turns a level into meshes: the track, the ground and the scenery, cut into chunks along Z.</summary>
    public sealed class WorldMesh
    {
        public const float ChunkLen = 60f;
        public readonly List<MeshData> Track = new List<MeshData>();
        public readonly List<MeshData> Scenery = new List<MeshData>();
        /// <summary>Animals that move. They are drawn every frame by Critters.Scene.</summary>
        public readonly List<Critter> Animals = new List<Critter>();
        readonly LevelData lv; readonly Theme th; Rng r;
        /// <summary>True when the sculpted models are there. Without them the simple look is used.</summary>
        bool Rich => ModelBank.Loaded;
        bool HasRiver => lv.World == 4 || (lv.World == 0 && lv.Place <= Place.River);
        /// <summary>Half the width of the water. In the river levels it is as wide as a lake.</summary>
        float Wide => lv.World == 0 && lv.Place == Place.River ? 17f : 4.2f;
        bool Is(Place p) => lv.World == 0 && lv.Place == p; bool Rocky => Is(Place.Canyon) || Is(Place.Cave);
        float[] _gy, _gx; int _placed; float _z0; int _nz;

        public WorldMesh(LevelData level) { lv = level; th = Theme.For(level); r = new Rng((uint)level.Number * 31u + 7u); BuildTrack(); BuildGround(); BuildCave(); BuildProps(); DropHidden(); Track.RemoveAll(m => m.T.Count == 0); Scenery.RemoveAll(m => m.T.Count == 0); }

        /// <summary>Takes out the faces of the scenery that no camera can ever see, such as the far sides of the houses. Faces near the track that catch the sun stay, because they make the shadows.</summary>
        void DropHidden()
        {
            if (!Rich) return; float yaw = (180 - th.SunYaw) * M.Deg, pit = th.SunPitch * M.Deg; var sun = -new Vector3(M.Sin(yaw) * M.Cos(pit), -M.Sin(pit), M.Cos(yaw) * M.Cos(pit));
            // The places the camera can come to, and which way it looks. Around the finish it looks everywhere.
            var eyes = new List<(Vector3 P, Vector3 F, bool All)>(); for (float s = 0; s < lv.FinishS + 10; s += 7) { var f = lv.At(s); eyes.Add((f.P + Vector3.UnitY * 5, f.F, s > lv.FinishS - 14)); } foreach (var q in lv.Pads) eyes.Add((q.F.P + Vector3.UnitY * 5, q.F.F, true));
            foreach (var m in Scenery)
            {
                var keep = new List<int>(m.T.Count); var near = new List<(Vector3 P, Vector3 F, bool All)>(); float lo = 1e9f, hi = -1e9f; foreach (var v in m.V) { lo = Math.Min(lo, v.Z); hi = Math.Max(hi, v.Z); }
                foreach (var e in eyes) if (e.P.Z > lo - th.FogEnd - 10 && e.P.Z < hi + (e.All ? 200 : 30)) near.Add(e);
                for (int i = 0, size; i < m.T.Count; i += size)
                {
                    // A leaf or a flag has two faces on the same corners. They stay or go together.
                    bool two = i + 5 < m.T.Count && m.T[i + 3] == m.T[i] && m.T[i + 4] == m.T[i + 2] && m.T[i + 5] == m.T[i + 1]; size = two ? 6 : 3;
                    Vector3 a = m.V[m.T[i]], b = m.V[m.T[i + 1]], c = m.V[m.T[i + 2]], n = M.Norm(Vector3.Cross(b - a, c - a)); float room = M.Abs(n.X) * 10 + M.Abs(n.Y) * 8 + M.Abs(n.Z) * 11, best = 1e9f; bool see = false;
                    foreach (var e in near)
                    {
                        var d = a - e.P; float l = d.X * d.X + d.Z * d.Z; best = Math.Min(best, l); if (see || (!two && Vector3.Dot(n, d) > room)) continue;
                        see = e.All || l < 20 * 20 || Vector3.Dot(d, e.F) > .45f * (float)Math.Sqrt(l + d.Y * d.Y); if (see && best < 34 * 34) break;
                    }
                    if (see || (best < 34 * 34 && (two || Vector3.Dot(n, sun) > 0))) for (int j = 0; j < size; j++) keep.Add(m.T[i + j]);
                }
                m.T.Clear(); m.T.AddRange(keep); m.Compact();
            }
        }

        // ---------- track ----------
        void BuildTrack()
        {
            foreach (var b in lv.Ribbons) for (int i = 0; i < b.Pts.Count - 1; i += 40) Track.Add(RibbonMesh(b, i, Math.Min(b.Pts.Count - 1, i + 40)));
            var pads = new MeshData(); int[] c = { 0x1766C2, 0x1F9A50, 0xFFC421, 0xF07A2B, 0xD8303A };
            foreach (var p in lv.Pads)
            {
                int k = c[p.Mult - 1]; float L = p.HalfLen * 2 - .12f; var piece = new MeshData();
                piece.Push().Move(0, -.3f, 0).Box(10, .6f, L, Col.Dark(k, .3f), .16f, k).Pop(); piece.Push().Move(0, .004f, 0).Box(9.3f, .012f, L - .7f, Col.Light(k, .55f), 0).Move(0, .006f, 0).Box(8.9f, .014f, L - 1.1f, k, 0).Pop();
                if (p.Mult == 5) for (int i = -3; i <= 3; i++) if (i != 0) { float zz = i * 2.9f; piece.Quad(new Vector3(-4, .032f, zz - .9f), new Vector3(0, .032f, zz + .5f), new Vector3(0, .032f, zz), new Vector3(-4, .032f, zz - 1.4f), 0xFFC421); piece.Quad(new Vector3(0, .032f, zz + .5f), new Vector3(4, .032f, zz - .9f), new Vector3(4, .032f, zz - 1.4f), new Vector3(0, .032f, zz), 0xFFC421); }
                PadText(piece, p.Mult, Math.Min(1.35f, L / 3.4f)); pads.Add(piece, p.F.P, p.F.Rot, 1);
            }
            Track.Add(pads);
            var arch = new MeshData(); var f = lv.At(lv.FinishS); arch.Add(Props.FinishArch(), f.P, f.Rot, 1);
            for (int i = 0; i < 12; i++) for (int j = 0; j < 2; j++) { float w = f.W * 2 / 12; arch.Add(new MeshData().Box(w, .02f, .5f, ((i + j) & 1) == 0 ? 0xFFFFFF : 0x24120C, 0), f.At(-f.W + (i + .5f) * w, .015f, j * .5f - .25f), f.Rot, 1); }
            Track.Add(arch);
        }
        /// <summary>A big round "x2" painted on a landing pad, white with a dark edge.</summary>
        static void PadText(MeshData m, int n, float size)
        {
            var lines = new List<List<Vector2>>(); List<Vector2> L(params float[] p) { var l = new List<Vector2>(); for (int i = 0; i < p.Length; i += 2) l.Add(new Vector2(p[i], p[i + 1])); lines.Add(l); return l; }
            void Arc(List<Vector2> l, float x, float y, float r, float from, float to) { for (int i = 0; i <= 10; i++) { float a = M.Lerp(from, to, i / 10f) * M.Deg; l.Add(new Vector2(x + r * M.Cos(a), y + r * M.Sin(a))); } }
            L(-1.35f, .35f, -.55f, 1.2f); L(-1.35f, 1.2f, -.55f, .35f);
            if (n == 1) L(.25f, 1.25f, .65f, 1.6f, .65f, 0); else if (n == 2) { var l = L(); Arc(l, .65f, 1.13f, .47f, 175, -38); l.Add(new Vector2(.15f, 0)); l.Add(new Vector2(1.2f, 0)); } else if (n == 3) { Arc(L(), .6f, 1.2f, .4f, 150, -90); Arc(L(), .6f, .4f, .42f, 90, -150); } else if (n == 4) L(.95f, 0, .95f, 1.6f, .15f, .5f, 1.25f, .5f); else { var l = L(1.15f, 1.6f, .35f, 1.6f, .27f, .88f); Arc(l, .65f, .5f, .5f, 125, -145); }
            for (int pass = 0; pass < 2; pass++)
            {
                float w = pass == 0 ? .27f : .17f, y = pass == 0 ? .05f : .065f; int c = pass == 0 ? 0x3A1407 : 0xFFFFFF; Vector3 P(Vector2 v) => new Vector3(v.X * size, y, (v.Y - .8f) * size);
                foreach (var l in lines) for (int i = 0; i < l.Count; i++)
                {
                    m.Push().Move(P(l[i]).X, y - .01f, P(l[i]).Z).Lathe(new[] { new Vector2(w * size, 0), new Vector2(w * size, .01f), new Vector2(0, .01f) }, 12, (a, b) => c).Pop(); if (i == 0) continue;
                    Vector3 a0 = P(l[i - 1]), a1 = P(l[i]), d = M.Norm(a1 - a0), r = new Vector3(d.Z, 0, -d.X) * (w * size); m.Quad(a0 - r, a1 - r, a1 + r, a0 + r, c);
                }
            }
        }

        MeshData RibbonMesh(Ribbon b, int from, int to)
        {
            var m = new MeshData(); const float bw = .5f, depth = .7f;
            int c0 = b.Style == 1 || b.Style == 2 ? th.Ramp : b.Style == 3 ? th.TriA : th.Track, c1 = b.Style == 1 || b.Style == 2 ? Col.Light(th.Ramp, .22f) : b.Style == 3 ? Col.Light(th.TriA, .25f) : th.Track2;
            for (int i = from; i < to; i++)
            {
                Frame a = b.Pts[i], z = b.Pts[i + 1]; float e = Math.Min(bw, a.W * .3f); int top = (((int)b.S[i] / 4) & 1) == 0 ? c0 : c1;
                if (b.Style == 1 || b.Style == 2) top = ((int)b.S[i] & 1) == 0 ? c0 : c1;
                float v0 = b.S[i] * .5f, v1 = v0 + Vector3.Distance(a.P, z.P) * .5f;
                if (Rich)
                {
                    // Three strips of planks: darker beside the rails, as if the rail kept the light away. Now and then a painted band.
                    bool wood = th.Deck == Surf.Planks; m.Surf = b.Style == 0 ? th.Deck : Surf.Planks; if (wood) top = Col.Mix(top, (i * 7 % 5) < 2 ? 0xFFE0A0 : 0xB8683A, (i * 13 % 7) * .035f); int band = b.Style == 0 ? ((int)b.S[i] + 9) % 28 : 9; if (band == 0 || band == 3) top = th.BandA; else if (band == 1 || band == 2) top = th.BandB;
                    float w0 = a.W - e, w1 = z.W - e, k0 = w0 - Math.Min(.8f, w0 * .4f), k1 = w1 - Math.Min(.8f, w1 * .4f); int edge = Col.Mix(top, th.Edge, .42f); float[] x0 = { -w0, -k0, k0, w0 }, x1 = { -w1, -k1, k1, w1 };
                    for (int q = 0; q < 3; q++)
                    {
                        int cl = q == 0 ? edge : top, cr = q == 2 ? edge : top; int p0 = m.Raw(a.At(x0[q], 0), a.U, cl, new Vector2(x0[q] * .5f, v0)), p1 = m.Raw(z.At(x1[q], 0), z.U, cl, new Vector2(x1[q] * .5f, v1)), p2 = m.Raw(z.At(x1[q + 1], 0), z.U, cr, new Vector2(x1[q + 1] * .5f, v1)), p3 = m.Raw(a.At(x0[q + 1], 0), a.U, cr, new Vector2(x0[q + 1] * .5f, v0));
                        m.T.AddRange(new[] { p0, p1, p2, p0, p2, p3 });
                    }
                    // At night the track has two lines of light.
                    if (th.Lines) { m.Skin(Surf.Paint, MeshData.Glow); var up = a.U * .014f; for (int q = -1; q <= 1; q += 2) { float g0 = q * (w0 - .30f), g1 = q * (w1 - .30f); int lc = q < 0 ? 0x35F0E6 : 0xFF58B0; m.Quad(a.At(g0 - .07f, 0) + up, z.At(g1 - .07f, 0) + up, z.At(g1 + .07f, 0) + up, a.At(g0 + .07f, 0) + up, lc, Vector2.Zero, Vector2.Zero, Vector2.Zero, Vector2.Zero); } m.Skin(Surf.Paint); }
                    if (band == 1 || band == 0 || band == 2) { m.Surf = Surf.Paint; int n = 5; for (int q = 0; q < n; q++) { float c = (q + .5f) / n * 2 - 1, h = .72f / n; var o = a.U * .012f; if (band == 1) { var lf = Vector3.Lerp(a.At((c - h) * w0, 0), z.At((c - h) * w1, 0), 1f) + o; var rt = z.At((c + h) * w1, 0) + o; var bk = a.At(c * w0, 0) + o; m.Face(bk, lf, rt, th.Gem); } else if (band == 2) { var lf = a.At((c - h) * w0, 0) + o; var rt = a.At((c + h) * w0, 0) + o; var fr = z.At(c * w1, 0) + o; m.Face(lf, fr, rt, th.Gem); } } }
                }
                else m.Quad(a.At(-a.W + e, 0), z.At(-z.W + e, 0), z.At(z.W - e, 0), a.At(a.W - e, 0), top);
                m.Surf = Surf.Paint;
                for (int s = -1; s <= 1; s += 2)
                {
                    float rl0 = s < 0 ? b.RailL[i] : b.RailR[i], rl1 = s < 0 ? b.RailL[i + 1] : b.RailR[i + 1];
                    Vector3 A(float x, float y) => a.At(s * x, y); Vector3 Z(float x, float y) => z.At(s * x, y);
                    void Q(Vector3 p, Vector3 q, Vector3 u, Vector3 v, int c) { if (s > 0) m.Quad(p, q, u, v, c); else m.Quad(v, u, q, p, c); }
                    // Patterned border: a strip with one bright triangle per metre and a cream line.
                    Q(A(a.W - e, 0), Z(z.W - e, 0), Z(z.W, 0), A(a.W, 0), th.Border);
                    var mid = (A(a.W - .02f, .012f) + Z(z.W - .02f, .012f)) * .5f; Vector3 t0 = A(a.W - e + .02f, .012f), t1 = Z(z.W - e + .02f, .012f); int tc = (i & 1) == 0 ? th.TriA : th.TriB;
                    if (s > 0) m.Face(t0, t1, mid, tc); else m.Face(t1, t0, mid, tc);
                    Q(A(a.W - e - .1f, .008f), Z(z.W - e - .1f, .008f), Z(z.W - e, .008f), A(a.W - e, .008f), 0xFFF6E0);
                    float o = 0; if (rl0 > .05f || rl1 > .05f)
                    {
                        const float th0 = .35f; o = th0; int cc = th.Curb, cd = Col.Dark(cc, .14f);
                        if (Rich)
                        {
                            // Rounded wooden rail with the grain along it.
                            m.Surf = th.Rail; Vector2 G(float l, float w) => new Vector2(l, .035f + w);
                            void W(Vector3 p, Vector3 q, Vector3 u, Vector3 v, int c, float w0, float w1) { if (s > 0) m.Quad(p, q, u, v, c, G(v0, w0), G(v1, w0), G(v1, w1), G(v0, w1)); else m.Quad(v, u, q, p, c, G(v0, w1), G(v1, w1), G(v1, w0), G(v0, w0)); }
                            W(A(a.W, 0), Z(z.W, 0), Z(z.W + .02f, rl1 * .8f), A(a.W + .02f, rl0 * .8f), Col.Dark(cc, .22f), 0, .05f); W(A(a.W + .02f, rl0 * .8f), Z(z.W + .02f, rl1 * .8f), Z(z.W + .1f, rl1), A(a.W + .1f, rl0), Col.Light(cc, .12f), .05f, .09f);
                            W(A(a.W + .1f, rl0), Z(z.W + .1f, rl1), Z(z.W + .27f, rl1), A(a.W + .27f, rl0), Col.Light(cc, .2f), .09f, .16f); W(A(a.W + .27f, rl0), Z(z.W + .27f, rl1), Z(z.W + th0, rl1 * .75f), A(a.W + th0, rl0 * .75f), cc, .16f, .2f); m.Surf = Surf.Paint; Q(A(a.W + th0, rl0 * .75f), Z(z.W + th0, rl1 * .75f), Z(z.W + th0, 0), A(a.W + th0, 0), Col.Dark(cc, .2f)); rl0 = rl1 = 0;
                        }
                        else { Q(A(a.W, 0), Z(z.W, 0), Z(z.W + .04f, rl1), A(a.W + .04f, rl0), cd); Q(A(a.W + .04f, rl0), Z(z.W + .04f, rl1), Z(z.W + th0, rl1), A(a.W + th0, rl0), cc); }
                    }
                    Q(A(a.W + o, rl0), Z(z.W + o, rl1), Z(z.W + o, -depth), A(a.W + o, -depth), th.Side);
                }
                m.Quad(z.At(-z.W - .3f, -depth), a.At(-a.W - .3f, -depth), a.At(a.W + .3f, -depth), z.At(z.W + .3f, -depth), Col.Dark(th.Side, .35f));
            }
            if (from == 0) End(m, b.Pts[0], -1); if (to == b.Pts.Count - 1) End(m, b.Pts[to], 1);
            return m;
        }
        void End(MeshData m, Frame f, int s)
        {
            Vector3 a = f.At(-f.W, 0), b = f.At(f.W, 0), c = f.At(f.W, -.7f), d = f.At(-f.W, -.7f); int k = Col.Light(th.Side, .15f);
            if (s < 0) m.Quad(a, b, c, d, k); else m.Quad(b, a, d, c, k);
        }

        // ---------- ground ----------
        float Depth => Rocky ? 11f : lv.World == 3 ? 15f : lv.World == 1 ? 6.5f : 5.5f;
        /// <summary>Ground height and track centre for a Z position. The track always moves towards +Z, so this is well defined.</summary>
        void Along(float z, out float y, out float x)
        {
            float k = M.Clamp((z - _z0) / 4f, 0, _nz - 1.01f); int i = (int)k; y = M.Lerp(_gy[i], _gy[i + 1], k - i); x = M.Lerp(_gx[i], _gx[i + 1], k - i);
        }
        /// <summary>The river winds through the plain and goes under the track. Distance from the track line.</summary>
        float River(float z) => Is(Place.River) ? 6f * M.Sin(z * .03f + lv.Number) : 21f * M.Sin(z * .023f + lv.Number * 1.3f) + 5f * M.Sin(z * .061f + lv.Number);
        const float Water = -1.45f;
        float Height(float dx, float z, float baseY)
        {
            if (Rich && HasRiver) { float d = M.Abs(dx - River(z)), dry = M.Smooth((d - Wide) / 5.5f); return M.Lerp(baseY - 2.7f, Land(dx, z, baseY), dry); }
            return Land(dx, z, baseY);
        }
        float Land(float dx, float z, float baseY)
        {
            float a = M.Abs(dx), n = M.Sin(dx * .13f + z * .05f) + M.Sin(z * .11f - dx * .07f);
            float far = M.Smooth((a - 22) / 50f);
            switch (lv.World)
            {
                case 0 when Rocky: { float edge = 19 + 3 * M.Sin(z * .06f + dx * .01f) + 2 * M.Sin(z * .17f); return baseY + n * .4f + M.Smooth((a - edge) / 6) * (13 + 3 * M.Sin(z * .045f + 1)) + M.Smooth((a - edge - 13) / 7) * (9 + 4 * M.Sin(z * .03f)); }
                case 1: case 3: return baseY;
                case 4: return baseY + n * .8f + far * 9f;
                default: return baseY + n * .55f + far * 5f;
            }
        }
        void BuildGround()
        {
            _z0 = lv.Guide[0].P.Z - 40; float z1 = lv.Guide[lv.Guide.Count - 1].P.Z + 200; _nz = (int)((z1 - _z0) / 4f) + 2; _gy = new float[_nz]; _gx = new float[_nz]; int g = 0;
            for (int i = 0; i < _nz; i++)
            {
                float z = _z0 + i * 4; while (g < lv.Guide.Count - 1 && lv.Guide[g].P.Z < z) g++;
                float y = 0; int n = 0; for (int k = Math.Max(0, g - 30); k <= Math.Min(lv.Guide.Count - 1, g + 30); k += 6) { y += lv.Guide[k].P.Y; n++; }
                float sag = 0; for (int k = Math.Max(0, g - 8); k <= Math.Min(lv.Guide.Count - 1, g + 8); k += 4) sag = Math.Max(sag, y / n - lv.Guide[k].P.Y);
                _gy[i] = y / n - Depth - sag; _gx[i] = lv.Guide[g].P.X;
            }
            for (int pass = 0; pass < 6; pass++) for (int i = 1; i < _nz - 1; i++) { _gx[i] = (_gx[i - 1] + 2 * _gx[i] + _gx[i + 1]) / 4; _gy[i] = Math.Min(_gy[i], (_gy[i - 1] + 2 * _gy[i] + _gy[i + 1]) / 4); }
            if (Rich) { RichGround(); return; }
            float[] xs = { -120, -80, -55, -38, -26, -16, -8, 0, 8, 16, 26, 38, 55, 80, 120 };
            for (int i = 0; i < _nz - 2; i += 2)
            {
                var m = Chunk(_z0 + i * 4); float za = _z0 + i * 4, zb = za + 8; Along(za, out var ya, out var xa); Along(zb, out var yb, out var xb);
                for (int j = 0; j < xs.Length - 1; j++)
                {
                    Vector3 P(float dx, float z, float y, float x) => new Vector3(x + dx, Height(dx, z, y), z);
                    int c = ((i / 2 + j) & 1) == 0 ? th.Ground : Col.Mix(th.Ground, th.Ground2, lv.World == 1 ? .35f : .4f);
                    m.Quad(P(xs[j], za, ya, xa), P(xs[j], zb, yb, xb), P(xs[j + 1], zb, yb, xb), P(xs[j + 1], za, ya, xa), c);
                }
            }
        }
        MeshData Chunk(float z) { int i = Math.Max(0, (int)((z - _z0) / ChunkLen)); while (Scenery.Count <= i) Scenery.Add(new MeshData()); return Scenery[i]; }

        public float GroundAt(float x, float z) { Along(z, out var y, out var cx); return Height(x - cx, z, y); }
        /// <summary>The ground that stops a fallen ball, and the water that catches it.</summary>
        public float LandAt(float x, float z) => lv.World == 1 ? GroundAt(x, z) - 5 : GroundAt(x, z);
        public float WaterAt(float x, float z) { if (lv.World == 1) return GroundAt(x, z); if (!Rich || !HasRiver) return -1e9f; Along(z, out var y, out var cx); return M.Abs(x - cx - River(z)) < Wide + 3 ? y + Water : -1e9f; }
        /// <summary>The number of the animal that stands where the ball is, or minus one. Animals that walk or fly are left out.</summary>
        public int AnimalAt(Vector3 p)
        {
            foreach (var c in Animals) { if (c.Habit != Habit.Graze && c.Habit != Habit.Cheer) continue; float dx = p.X - c.Home.X, dz = p.Z - c.Home.Z, r = .75f * c.Scale + .5f, h = p.Y - c.Home.Y; if (h > -1 && h < 2.6f * c.Scale && dx * dx + dz * dz < r * r) return (int)c.Kind; }
            return -1;
        }
        struct Solid { public Vector3 P; public float R, H; }
        readonly List<Solid> _solids = new List<Solid>();
        /// <summary>How wide a model is down where a ball can touch it, and how high it is.</summary>
        static Vector2 Body(MeshData m, float sc)
        {
            float wide = 0, high = 0; foreach (var v in m.V) { high = Math.Max(high, v.Y); if (v.Y * sc < 1.9f) wide = Math.Max(wide, v.X * v.X + v.Z * v.Z); }
            return new Vector2(M.Sqrt(wide) * .86f, high);
        }
        /// <summary>How far a ball of this size has to move to get out of a house, a trunk or a rock. Zero when it touches none.</summary>
        public Vector3 PushOut(Vector3 p, float size)
        {
            foreach (var s in _solids)
            {
                float dz = p.Z - s.P.Z; if (M.Abs(dz) > s.R + size) continue; float dx = p.X - s.P.X, up = (p.Y - s.P.Y) / Math.Max(.1f, s.H); if (up > 1) continue;
                float r = s.R * (1 - M.Clamp01((up - .45f) / .55f)) + size, d = dx * dx + dz * dz; if (d >= r * r) continue; d = M.Sqrt(d);
                return (d < .01f ? Vector3.UnitX : new Vector3(dx / d, 0, dz / d)) * (r - d);
            }
            return Vector3.Zero;
        }
        public float TrackX(float z) { Along(z, out _, out var x); return x; }
        static float Wave(float x, float z, float f, float p) => M.Sin(x * f + p + 1.7f * M.Sin(z * f * .8f + p * 2)) * M.Sin(z * f * 1.1f - p + 1.3f * M.Sin(x * f * .7f));
        /// <summary>Ground colour: golden grass with greener places and bare earth, without hard edges.</summary>
        int GroundColor(float x, float z, float dx)
        {
            if (lv.World == 2)
            {
                float worn = M.Smooth(.5f + .8f * Wave(x, z, .07f, 1)), pale = Wave(x, z, .17f, 3) * .5f + .5f, weed = M.Smooth(Wave(x, z, .09f, 5) * 2.4f - 1.1f); int e = Col.Mix(0xE9AE70, 0xD08A52, worn); e = Col.Mix(e, 0xFFDFA8, pale * .4f); return Col.Mix(e, 0xA8AE4E, weed * .2f);
            }
            if (lv.World == 4)
            {
                float shade = M.Smooth(.5f + .7f * Wave(x, z, .06f, 2)), sun = Wave(x, z, .15f, 4) * .5f + .5f; int e = Col.Mix(0xF4F8FF, 0xD3E2F8, shade * .8f); e = Col.Mix(e, 0xFFF4EC, sun * .4f); return Col.Mix(e, 0xBFDDF5, M.Clamp01((9.5f - M.Abs(dx - River(z))) / 3f));
            }
            if (Rocky)
            {
                // Red rock in bands, as if painted.
                Along(z, out var gy, out _); float hh = Height(dx, z, gy) - gy; int[] band = { 0xC96A3C, 0xE8955A, 0xB8532F, 0xF0B478, 0xD27A44, 0xA84A2C }; float q = hh * .42f + .5f * Wave(x, z, .08f, 2) + 20; int i = (int)q; int e = Col.Mix(band[i % 6], band[(i + 1) % 6], M.Smooth((q - i - .7f) / .3f));
                return hh < 1.2f ? Col.Mix(0xE2A066, 0xCF8450, Wave(x, z, .09f, 3) * .5f + .5f) : e;
            }
            bool lush = Is(Place.Forest) || Is(Place.River); float green = M.Smooth(.5f + .9f * Wave(x, z, .055f, 1)) * (Is(Place.Village) ? .3f : 1) * (lush ? .55f : 1) + (lush ? .45f : 0), dirt = M.Smooth(Wave(x, z, .10f, 4) * 2.2f - (Is(Place.Village) ? 0 : .9f)), light = Wave(x, z, .19f, 2) * .5f + .5f;
            int c = Col.Mix(th.Ground, th.Ground2, green * .9f); c = Col.Mix(c, 0xC98A4C, dirt * .75f); c = Col.Mix(c, 0xFFE08A, light * .22f); float rv = M.Abs(dx - River(z)); c = Col.Mix(c, 0x7FB03E, M.Clamp01(1 - (rv - 8) / 9f) * .8f); c = Col.Mix(c, 0xF0D49A, M.Clamp01((9.2f - rv) / 2f)); return Col.Mix(c, 0x6E7A3A, M.Clamp01(1 - M.Abs(dx) / 5f) * .35f);
        }
        /// <summary>The sea: deep and light places, with small waves that catch the sun.</summary>
        void Sea()
        {
            float[] xs = { -230, -150, -105, -75, -56, -44, -36, -30, -25, -20, -15, -10, -5, 0, 5, 10, 15, 20, 25, 30, 36, 44, 56, 75, 105, 150, 230 };
            for (int i = 0; i < _nz - 2; i++)
            {
                var m = Chunk(_z0 + i * 4); m.Surf = Surf.Metal; m.Sway = 0; int b0 = m.V.Count;
                for (int e = 0; e < 2; e++) foreach (float dx in xs)
                {
                    float z = _z0 + (i + e) * 4; Along(z, out var y, out var cx); float x = cx + dx, deep = M.Smooth(.5f + .8f * Wave(x, z, .045f, 1)), foam = M.Clamp01(Wave(x, z, .33f, 2) * 2.6f - 1.5f); int c = Col.Mix(0x3FD4D2, 0x0F86B8, deep); c = Col.Mix(c, 0xE8FFFB, foam * .5f);
                    var n = M.Norm(new Vector3(.16f * Wave(x, z, .4f, 5), 1, .16f * Wave(x, z, .47f, 8))); m.Raw(new Vector3(x, y, z), n, c, new Vector2(x, z) * .2f);
                }
                for (int j = 0; j < xs.Length - 1; j++) { int a = b0 + j, b = a + xs.Length; m.T.AddRange(new[] { a, b, b + 1, a, b + 1, a + 1 }); }
                m.Surf = Surf.Paint;
            }
        }
        /// <summary>Wet streets that mirror the night sky, with glowing lines and bright side streets.</summary>
        void Streets()
        {
            float[] xs = { -230, -130, -80, -50, -30, -14, 0, 14, 30, 50, 80, 130, 230 }; float[] road = { -26, 26, -72, 72 };
            for (int i = 0; i < _nz - 3; i += 2)
            {
                var m = Chunk(_z0 + i * 4); m.Surf = Surf.Paint; m.Sway = 0; int b0 = m.V.Count; float za = _z0 + i * 4, zb = za + 8;
                foreach (float z in new[] { za, zb }) foreach (float dx in xs) { Along(z, out var y, out var cx); float x = cx + dx; m.Raw(new Vector3(x, y, z), Vector3.UnitY, Col.Mix(0x281A5E, 0x3A2272, Wave(x, z, .06f, 2) * .5f + .5f), new Vector2(x, z) * .2f); }
                for (int j = 0; j < xs.Length - 1; j++) { int a = b0 + j, b = a + xs.Length; m.T.AddRange(new[] { a, b, b + 1, a, b + 1, a + 1 }); }
                void Line(float x0, float x1, float z0, float z1, int c) { Along(z0, out var y0, out var c0); Along(z1, out var y1, out var c1); m.Quad(new Vector3(c0 + x0, y0 + .06f, z0), new Vector3(c1 + x0, y1 + .06f, z1), new Vector3(c1 + x1, y1 + .06f, z1), new Vector3(c0 + x1, y0 + .06f, z0), c, Vector2.Zero, Vector2.Zero, Vector2.Zero, Vector2.Zero); }
                m.Skin(Surf.Paint, MeshData.Glow); foreach (float r0 in road) { Line(r0 - 4.6f, r0 - 4.3f, za, zb, 0xFF58B0); Line(r0 + 4.3f, r0 + 4.6f, za, zb, 0x35D8E6); Line(r0 - .15f, r0 + .15f, za + 1, za + 5, 0xFFD766); }
                if (i % 12 == 0) foreach (float q in new[] { 1f, 6f }) Line(-120, 120, za + q, za + q + .35f, 0x8E5CF0);
                m.Skin(Surf.Paint);
            }
        }
        void RichGround()
        {
            if (lv.World == 1) { Sea(); return; } if (lv.World == 3) { Streets(); return; }
            float[] xs = { -150, -110, -84, -64, -50, -42, -37, -33, -29, -26, -23, -20, -17, -14, -11, -8, -5, -2, 2, 5, 8, 11, 14, 17, 20, 23, 26, 29, 33, 37, 42, 50, 64, 84, 110, 150 };
            for (int i = 0; i < _nz - 2; i++)
            {
                var m = Chunk(_z0 + i * 4); m.Surf = Rocky ? Surf.Rock : lv.World == 0 ? Surf.Grass : lv.World == 2 ? Surf.Rock : Surf.Paint; m.Sway = 0; int[] row = new int[xs.Length * 2];
                for (int e = 0; e < 2; e++) for (int j = 0; j < xs.Length; j++)
                {
                    float z = _z0 + (i + e) * 4; Along(z, out var y, out var cx); float x = cx + xs[j], h = Height(xs[j], z, y); var n = M.Norm(new Vector3(Height(xs[j] - 1, z, y) - Height(xs[j] + 1, z, y), 2, Height(xs[j], z - 1, y) - Height(xs[j], z + 1, y)));
                    row[e * xs.Length + j] = m.Raw(new Vector3(x, h, z), n, GroundColor(x, z, xs[j]), new Vector2(x, z) * .17f);
                }
                for (int j = 0; j < xs.Length - 1; j++) { int a = row[j], b = row[xs.Length + j], c = row[xs.Length + j + 1], d = row[j + 1]; m.T.AddRange(new[] { a, b, c, a, c, d }); }
                // Water: light in the middle of the stream, clear at the banks.
                if (HasRiver) for (int e = 0; e < 2; e++) for (int j = 0; j < 5; j++)
                {
                    float z = _z0 + (i + e) * 4; Along(z, out var y, out var cx); float q = j - 2, x = cx + River(z) + q * (Wide + 3) * .5f, wv = Wave(x, z, .5f, 3) * .5f + .5f; int c = lv.World == 4 ? Col.Mix(0x8CCBF2, 0xDDF3FF, wv) : M.Abs(q) > 1.5f ? 0xBFEFE6 : Col.Mix(0x2AA7C4, 0x6FD6DE, wv); m.Surf = Surf.Metal;
                    int v = m.Raw(new Vector3(x, y + Water, z), Vector3.UnitY, c, new Vector2(x, z) * .2f); if (e == 1 && j > 0) m.T.AddRange(new[] { v - 6, v - 1, v, v - 6, v, v - 5 });
                }
                m.Surf = Surf.Paint;
            }
            // Tufts of long grass that sway, and some flowers.
            if (lv.World == 4) return; float gap = Rocky ? 2.2f : Is(Place.Village) ? .9f : lv.World == 0 ? .36f : 1.5f; var g = new Rng((uint)lv.Number * 77u + 3u); float end = _z0 + (_nz - 40) * 4; int[] petals = { 0xFF6A3D, 0xFFF3DA, 0xF0457F, 0xFFD23A, 0x9A6BE8 };
            for (float z = _z0 + 20; z < end; z += gap)
            {
                float d = 3.2f + 30f * M.Abs(g.Range(-1f, 1f)) * g.Range(.25f, 1f); if (g.Range(0, 2) == 0) d = -d; Along(z, out var y, out var cx); if (HasRiver && M.Abs(d - River(z)) < Wide + 3.3f) continue; float x = cx + d, h = Height(d, z, y); var m = Chunk(z); m.Surf = Surf.Paint; int c = lv.World == 2 ? 0xA9A84C : GroundColor(x, z, d); bool flower = g.Range(0, 9) == 0; float tall = g.Range(.5f, 1.15f) * (flower ? .8f : 1);
                int blades = flower ? 2 : 5; int petal = petals[g.Range(0, 5)];
                for (int b = 0; b < blades; b++)
                {
                    float ox = g.Range(-.32f, .32f), oz = g.Range(-.2f, .2f), lean = ox * 1.1f + g.Range(-.12f, .12f), L = tall * g.Range(.7f, 1.15f), w = .075f; var n = new Vector3(0, 1, 0); int low = Col.Mix(c, 0x5A5A20, .35f), top = Col.Mix(c, 0xFFF0A0, .45f); var tip = new Vector3(x + ox + lean, h + L, z + oz);
                    int v0 = m.Raw(new Vector3(x + ox - w, h - .05f, z + oz), n, low, Vector2.Zero, 0), v1 = m.Raw(tip, n, top, Vector2.Zero, 30), v2 = m.Raw(new Vector3(x + ox + w, h - .05f, z + oz), n, low, Vector2.Zero, 0); m.T.AddRange(new[] { v0, v1, v2 });
                    if (flower) for (int k = 0; k < 5; k++) { float a0 = k * 1.2566f; Vector3 O(float a, float d) => tip + new Vector3(M.Sin(a) * d, M.Cos(a) * d * .85f, -.03f - d * .2f); int p0 = m.Raw(O(a0 - .5f, .15f), n, petal, Vector2.Zero, 30), p1 = m.Raw(O(a0 + .5f, .15f), n, petal, Vector2.Zero, 30), p2 = m.Raw(tip + new Vector3(0, 0, -.06f), n, 0xFFE27A, Vector2.Zero, 30); m.T.AddRange(new[] { p2, p0, p1 }); }
                }
            }
        }
        /// <summary>Flags beside the track, rock arches over it, balloons above it, and the crowd at the end.</summary>
        int Gates => lv.World == 2 || Is(Place.Village) ? 5 : lv.World == 3 ? 3 : 2;
        void Extras()
        {
            bool Free(float s, float room) { foreach (var o in lv.Obstacles) if (M.Abs(o.S - s) < room) return false; foreach (var (a, b) in lv.Tunnels) if (s > a - room && s < b + room) return false; return s < lv.FinishS - room; }
            var flags = new MeshData[6]; for (int i = 0; i < 6; i++) flags[i] = Props.Flag(i); int n = 0;
            foreach (var b in lv.Ribbons)
            {
                if (b.Style != 0) continue; for (int i = 6; i < b.Pts.Count - 4; i += 11)
                {
                    float s = b.S[i]; if (s < 42 || !Free(s, 9)) continue; n++; for (int q = -1; q <= 1; q += 2) { if ((q < 0 ? b.RailL[i] : b.RailR[i]) < .2f) continue; var f = b.Pts[i]; if (f.U.Y < .85f || !Beside(f.At(q * (f.W + .55f), 0), .35f)) continue; _poles.Add(f.At(q * (f.W + .55f), 0)); Chunk(f.P.Z).Add(flags[(n + (q > 0 ? 3 : 0)) % 6], f.At(q * (f.W + .55f), 0), M.AxisAngle(Vector3.UnitY, q > 0 ? .5f : M.PI - .5f), 1); }
                }
            }
            if (lv.Boss == BossKind.None) for (int k = 0; k < Gates; k++) for (float s = lv.FinishS * (.3f + k * .7f / Gates), e = s + 60; s < e; s += 4)
            {
                if (!Free(s, 13)) continue; bool flies = false; foreach (var o in lv.Obstacles) if (o is Spring && s > o.S && s < o.S + 42) flies = true; foreach (var z in lv.Zones) if (M.Abs(s - z.A) < 14 || M.Abs(s - z.B) < 14) flies = true; if (flies) continue;   // a ball that was thrown up must not meet a rock, and a magic gate stands alone
                var f = lv.At(s); if (Arches.Exists(a => M.Abs(a - f.P.Z) < 24)) continue; int roads = 0; foreach (var b in lv.Ribbons) if (s > b.S0 && s < b.S1) roads++; if (roads != 1 || f.W > 4.4f || M.Abs(f.F.Y) > .25f) continue; bool stands = true; for (float x = 5.2f; x < 8.5f; x++) stands &= Beside(f.At(x, 0), .3f) && Beside(f.At(-x, 0), .3f); if (!stands) continue;
                Chunk(f.P.Z).Add(lv.World == 4 ? ModelBank.Get("icearch") : lv.World == 3 ? Props.LanternGate() : lv.World == 2 || Is(Place.Village) || Is(Place.Forest) || Is(Place.River) ? Props.Bunting(k * 3) : ModelBank.Get("arch"), f.P, M.AxisAngle(Vector3.UnitY, (float)Math.Atan2(f.F.X, f.F.Z)), 1); Arches.Add(f.P.Z); for (float x = 5; x < 9; x++) { _poles.Add(f.At(x, 0)); _poles.Add(f.At(-x, 0)); } for (int q = -1; q <= 1; q += 2) { var p = f.At(q * 11, 0); _pens.Add(new Vector3(p.X, 2, p.Z)); } break;
            }
            float zs = lv.Guide[0].P.Z, ze = lv.At(lv.FinishS).P.Z; int c = 0; bool night = lv.World == 3; float step = night ? 13 : lv.World == 4 ? 90 : 48;
            for (float z = zs + (night ? 20 : 55); z < ze + 120; z += step, c++)
            {
                float q = (c & 1) == 0 ? 1 : -1, d = night ? r.Range(9f, 30f) : r.Range(19f, 46f), y = lv.At(M.Clamp(z - zs, 0, lv.FinishS)).P.Y;
                if (night) _pens.Add(new Vector3(TrackX(z) + q * d, 3, z));
                Animals.Add(new Critter { Kind = night ? Beast.Dolphin : Beast.Bird, Habit = Habit.Float, Started = night ? 3 : -1, Home = new Vector3(TrackX(z) + q * d, night ? y + r.Range(5f, 16f) : Math.Max(GroundAt(TrackX(z), z) + r.Range(19f, 27f), GroundAt(TrackX(z) + q * d, z) + 13), z), Phase = M.Frac(c * .29f + lv.Number * .13f), Scale = night ? r.Range(.7f, 1.3f) : r.Range(.9f, 1.5f) });
            }
            if (night) for (int i = 0; i < 12; i++) { float lane = i % 4 < 2 ? 26 : -26; float way = (i & 1) == 0 ? 1 : -1; Animals.Add(new Critter { Habit = Habit.Drive, Home = new Vector3(lane + way * 2.1f, 0, i * 29), Side = way, Phase = M.Frac(i * .37f), Scale = 1.15f }); }
            Beast[] crowd = lv.World == 0 ? new[] { Beast.Elephant, Beast.Zebra, Beast.Giraffe, Beast.Zebra, Beast.Elephant } : lv.World == 1 ? new[] { Beast.Monkey, Beast.Flamingo, Beast.Monkey, Beast.Flamingo, Beast.Elephant } : lv.World == 2 ? new[] { Beast.Camel, Beast.Monkey, Beast.Camel, Beast.Monkey, Beast.Elephant } : lv.World == 3 ? new[] { Beast.Giraffe, Beast.Monkey, Beast.Elephant, Beast.Monkey, Beast.Camel } : new[] { Beast.Gorilla, Beast.Zebra, Beast.Gorilla, Beast.Monkey, Beast.Elephant };
            Greeters(crowd); if (lv.Pads.Count < 5) return; var stand = Props.Stand();
            for (int q = -1; q <= 1; q += 2)
            {
                for (int g = 0; g < 2; g++)
                {
                var f = lv.Pads[1 + g * 3].F; if (g == 1) f.P -= f.F * 1.5f; Chunk(f.P.Z).Add(stand, f.At(q * 8.2f, 0), q > 0 ? f.Rot : M.Then(M.AxisAngle(Vector3.UnitY, M.PI), f.Rot), 1); for (int k = -1; k <= 1; k++) { var p = f.At(q * 10.2f, 0, k * 5.5f); _pens.Add(new Vector3(p.X, 3.8f, p.Z)); }
                for (int i = g * 2; i < 3 + g * 2; i++) { bool big = (i & 1) == 0; var d = new Vector3(q * (big ? 11.8f : 8.4f), big ? .85f : -.05f, (i - 1 - g * 2) * 4.4f); var h = f.At(d.X, d.Y, d.Z); Animals.Add(new Critter { Kind = crowd[i], Habit = Habit.Cheer, Home = h, Yaw = (float)Math.Atan2(-f.R.X * q, -f.R.Z * q) - q * .35f, Scale = crowd[i] == Beast.Monkey || crowd[i] == Beast.Gorilla ? 1.55f : crowd[i] == Beast.Flamingo ? 1.25f : 1.03f, Phase = i * .23f + (q > 0 ? .4f : 0) });
                    // A smaller friend on the other step.
                    var pal = lv.World == 0 || i == 1 ? Beast.Monkey : lv.World == 1 ? Beast.Flamingo : lv.World == 4 ? Beast.Gorilla : Beast.Monkey; Animals.Add(new Critter { Kind = pal, Habit = Habit.Cheer, Home = f.At(q * (big ? 8.4f : 11.8f), big ? -.05f : .85f, d.Z + .4f), Yaw = (float)Math.Atan2(-f.R.X * q, -f.R.Z * q) - q * .35f, Scale = pal == Beast.Flamingo ? 1.2f : 1.3f, Phase = i * .31f + (q > 0 ? .7f : .1f) }); }
                }
                for (int i = 0; i < 5; i++) { var g = lv.Pads[i].F; Chunk(g.P.Z).Add(flags[(i * 2 + (q > 0 ? 1 : 0)) % 6], g.At(q * 5.2f, 0, 0), M.AxisAngle(Vector3.UnitY, q > 0 ? .5f : M.PI - .5f), .5f); } // low, so that they never hide the ball from the winning camera
            }
        }
        /// <summary>How high birds circle: far above the land, and also above every hill of the track nearby.</summary>
        float SkyAt(float z) { float y = GroundAt(TrackX(z), z) + 24; foreach (var g in lv.Guide) if (M.Abs(g.P.Z - z) < 34) y = Math.Max(y, g.P.Y + 14); if (Rocky) for (int i = -1; i <= 1; i++) y = Math.Max(y, Math.Max(GroundAt(TrackX(z) - 34, z + i * 26), GroundAt(TrackX(z) + 34, z + i * 26)) + 13); return y; }
        /// <summary>Where arches stand over the track. A running herd goes around them.</summary>
        public readonly List<float> Arches = new List<float>();
        public float HerdX(float z, float side) { float x = TrackX(z) + side; foreach (var a in Arches) x += (side < 0 ? -1 : 1) * 4.4f * M.Smooth(1.6f - M.Abs(z - a) / 9); return x; }
        /// <summary>The places of the animals: x, how much room they need, z.</summary>
        readonly List<Vector3> _poles = new List<Vector3>();   // flags and the feet of arches
        readonly List<Vector3> _pens = new List<Vector3>();
        bool NoBeast(float x, float z, float room) { foreach (var u in _pens) { float dx = u.X - x, dz = u.Z - z, need = u.Y + room; if (dx * dx + dz * dz < need * need) return false; } return true; }
        /// <summary>The same for something tall that stands far below the track.</summary>
        bool Apart(Vector3 p, float room) { foreach (var b in lv.Ribbons) foreach (var g in b.Pts) { float x = g.P.X - p.X, z = g.P.Z - p.Z, need = g.W + room; if (M.Abs(z) < need && x * x + z * z < need * need) return false; } return true; }
        /// <summary>True if this place keeps a distance from every road. Where the track splits, the place beside one road can be in the middle of the other.</summary>
        bool Blocked(Vector3 p, float rad) { foreach (var o in lv.Obstacles) if (o.Blocks(p, rad)) return true; return false; }
        bool Beside(Vector3 p, float room)
        {
            foreach (var b in lv.Ribbons) foreach (var f in b.Pts)
            {
                var d = p - f.P; if (M.Abs(Vector3.Dot(d, f.F)) < .8f + room * .5f && M.Abs(Vector3.Dot(d, f.R)) < f.W + room && M.Abs(d.Y) < 5) return false;
            }
            return true;
        }
        /// <summary>Two animals on small wooden towers beside the start, who wave at the player.</summary>
        void Greeters(Beast[] crowd)
        {
            var perch = Props.Perch(); var ahead = lv.At(10).P - lv.At(1).P; ahead.Y = 0; ahead = M.Norm(ahead); var right = Vector3.Cross(Vector3.UnitY, ahead); var eye = lv.At(2).P - ahead * 6.1f; // where the camera waits at the start
            for (int q = -1; q <= 1; q += 2)
            {
                // So far ahead that a narrow phone screen shows them whole.
                bool big = q < 0; float half = big ? 3f : 2.1f, s = -1, best = -9; for (float t = 20; t <= 64; t += 2)
                {
                    var g = lv.At(t); if (M.Abs(g.F.Y) > .4f) continue; var d = g.At(q * (g.W + 2.5f), 0) - eye; var spot = d + eye; if (!Beside(spot, 2.3f) || Blocked(spot, 1.6f) || _poles.Exists(o => (o - spot).Length() < 2.6f)) continue; float deep = Vector3.Dot(d, ahead), room = .238f * deep - M.Abs(Vector3.Dot(d, right)) - half; if (room > best) { best = room; s = t; } if (room > 0) break;
                }
                // Where even the best place is too narrow for a big animal, a second monkey waves, or nobody.
                if (s < 0 || best < (big ? -.9f : -.4f)) continue; var f = lv.At(s); var k = big ? crowd[0] : Beast.Monkey; if (big && k == Beast.Monkey) k = Beast.Flamingo; if (big && best < 0 && k != Beast.Flamingo) k = Beast.Monkey; var at = f.At(q * (f.W + 2.5f), .1f); for (int i = -1; i <= 1; i++) _poles.Add(at + ahead * (i * 1.7f)); Chunk(f.P.Z).Add(perch, at, Quaternion.Identity, 1);
                Animals.Add(new Critter { Kind = k, Habit = Habit.Cheer, Home = at, Yaw = (float)Math.Atan2(-f.R.X * q - f.F.X * 1.6f, -f.R.Z * q - f.F.Z * 1.6f), Scale = k == Beast.Monkey ? 1.7f : k == Beast.Gorilla ? 1.5f : k == Beast.Flamingo ? 1.4f : .9f, Phase = .3f + q * .2f, Started = 1 });
            }
        }
        /// <summary>Wooden legs under the track, so that it stands on the ground and does not float.</summary>
        void Legs()
        {
            for (float s = 8; s < lv.FinishS; s += lv.World == 3 ? 18 : 9)
            {
                var f = lv.At(s); if (f.U.Y < .8f) continue; var m = Chunk(f.P.Z); var top = new Vector3[2]; var foot = new Vector3[2]; bool ok = true;
                for (int k = 0; k < 2; k++) { int q = k * 2 - 1; top[k] = f.At(q * (f.W - .25f), -.6f); var o = f.R * (q * .55f); foot[k] = new Vector3(top[k].X + o.X, 0, top[k].Z + o.Z); foot[k].Y = GroundAt(foot[k].X, foot[k].Z) - 1.4f; if (top[k].Y - foot[k].Y < 1.2f) ok = false; }
                if (!ok) continue; int lg = th.Leg; m.Skin(lv.World == 3 ? Surf.Metal : Surf.Planks); Beam(m, foot[0], top[0], .17f, lg); Beam(m, foot[1], top[1], .17f, lg); Beam(m, Vector3.Lerp(foot[0], top[0], .25f), Vector3.Lerp(foot[1], top[1], .8f), .09f, Col.Light(lg, .2f)); Beam(m, Vector3.Lerp(foot[0], top[0], .8f), Vector3.Lerp(foot[1], top[1], .25f), .09f, Col.Light(lg, .2f)); Beam(m, top[0], top[1], .15f, Col.Dark(lg, .15f)); m.Skin(Surf.Paint);
            }
        }
        internal static void Beam(MeshData m, Vector3 a, Vector3 b, float r, int c)
        {
            var d = M.Norm(b - a); var x = M.Norm(Vector3.Cross(M.Abs(d.Y) > .9f ? Vector3.UnitZ : Vector3.UnitY, d)); var y = Vector3.Cross(d, x); float L = Vector3.Distance(a, b) * .5f;
            Vector3[] q = { x * r + y * r, x * r - y * r, -x * r - y * r, -x * r + y * r };
            for (int i = 0; i < 4; i++) { var p0 = q[i]; var p1 = q[(i + 1) & 3]; float w = i * .25f + .03f; m.Quad(a + p1, b + p1, b + p0, a + p0, c, new Vector2(0, w + .16f), new Vector2(L, w + .16f), new Vector2(L, w), new Vector2(0, w)); }
        }

        bool InCave(float z) { foreach (var (a, b) in lv.Tunnels) if (z > lv.At(a).P.Z - 4 && z < lv.At(b).P.Z + 4) return true; return false; }
        /// <summary>A long cave around the track, with crystals that shine on the walls.</summary>
        void BuildCave()
        {
            const int N = 16; foreach (var (a, b) in lv.Tunnels)
            {
                int count = (int)((b - a) / 3) + 1; var ring = new Vector3[count, N + 1, 2]; var rnd = new Rng(77);
                for (int i = 0; i < count; i++)
                {
                    var f = lv.At(a + i * (b - a) / (count - 1)); var flat = M.Norm(new Vector3(f.F.X, 0, f.F.Z)); var side = Vector3.Cross(Vector3.UnitY, flat);
                    for (int k = 0; k <= N; k++) for (int o = 0; o < 2; o++)
                    {
                        // From deep on the left, over the top, to deep on the right.
                        float t = k / (float)N * 2 - 1, an = t * M.PI * .5f, bump = .8f * M.Sin(i * 1.7f + k * 2.3f) + .6f * M.Sin(i * .6f - k * 1.1f), rx = 10.2f + bump + o * 3.2f, ry = 9.4f + bump + o * 2.6f; bool low = M.Abs(t) > .8f; float x = low ? (t < 0 ? -1 : 1) * rx : rx * M.Sin(an / .8f), y = low ? M.Lerp(0, -15, (M.Abs(t) - .8f) / .2f) : ry * M.Cos(an / .8f);
                        ring[i, k, o] = f.P + side * x + Vector3.UnitY * y;
                    }
                }
                int Rock(int i, int k, int o) { float q = M.Sin(i * .9f + k * 1.9f) * .5f + .5f; return o == 1 ? Col.Mix(0xB8583A, 0xE2935E, q) : Col.Mix(0x54468E, 0x8068B4, q); }
                for (int i = 0; i < count - 1; i++) for (int k = 0; k < N; k++) for (int o = 0; o < 2; o++)
                {
                    var m = Chunk(ring[i, k, o].Z); m.Skin(Surf.Rock); Vector3 p = ring[i, k, o], q = ring[i, k + 1, o], u = ring[i + 1, k + 1, o], v = ring[i + 1, k, o]; int c = Rock(i, k, o); if (o == 0) m.Quad(p, q, u, v, c); else m.Quad(v, u, q, p, c); m.Skin(Surf.Paint);
                }
                // The two mouths of the cave.
                for (int e = 0; e < 2; e++) { int i = e * (count - 1); for (int k = 0; k < N; k++) { var m = Chunk(ring[i, k, 0].Z); m.Skin(Surf.Rock); Vector3 p = ring[i, k, 0], q = ring[i, k + 1, 0], u = ring[i, k + 1, 1], v = ring[i, k, 1]; if (e == 0) m.Quad(v, u, q, p, 0xC97248); else m.Quad(p, q, u, v, 0xC97248); m.Skin(Surf.Paint); } }
                int[] glow = { 0x5FF0FF, 0xFF7AD0, 0xFFD766, 0x9A8CFF }; int no = 0; for (float at = a + 10; at < b - 6; at += 7, no++)
                {
                    // Crystals that grow up from the dark beside the track.
                    var f = lv.At(at); float q = (no & 1) == 0 ? 1 : -1; var g = new MeshData().Skin(Surf.Metal, MeshData.Glow); int c = glow[no % 4]; for (int j = 0; j < 5; j++) g.Push().Turn(j == 0 ? 0 : 20, j * 90, 0).Cyl(.55f - j * .06f, .5f - j * .06f, 5.6f - j * .9f, j % 2 == 0 ? c : Col.Mix(c, 0x3A2C80, .35f), 6).Move(0, 5.6f - j * .9f, 0).Cyl(.5f - j * .06f, .02f, 1.1f, Col.Light(c, .45f), 6).Pop();
                    var p = f.P + f.R * (q * (f.W + rnd.Range(5.4f, 6.4f))); p.Y -= rnd.Range(4.8f, 6.2f); Chunk(p.Z).Add(g, p, M.AxisAngle(Vector3.UnitY, no * 1.3f), rnd.Range(.75f, 1.05f));
                }
                var lamp = Props.Lamp(0); for (float s = a + 8; s < b - 4; s += 18) { var f = lv.At(s); for (int q = -1; q <= 1; q += 2) { bool free = true; foreach (var o in lv.Obstacles) if (M.Abs(o.S - s) < 4) free = false; foreach (var w in lv.Ribbons) if (w.Style == 3 && s > w.S0 - 3 && s < w.S1 + 3) free = false; if (free && Beside(f.At(q * (f.W + 1), 0), .7f)) Chunk(f.P.Z).Add(lamp, f.At(q * (f.W + 1.0f), -.9f), Quaternion.Identity, .8f); } }
            }
        }

        // ---------- scenery ----------
        void BuildProps()
        {
            var cache = new Dictionary<string, MeshData>(); MeshData Get(string k, Func<MeshData> f) { if (!cache.TryGetValue(k, out var v)) cache[k] = v = f(); return v; }
            float zEnd = lv.Guide[lv.Guide.Count - 1].P.Z + 90; int side = 1, step = 0; var used = new List<Vector3>(); var bodies = new Dictionary<MeshData, Vector2>(); var reach = new Dictionary<MeshData, float>(); var bulks = new List<Vector3>();
            float Reach(MeshData m) { if (reach.TryGetValue(m, out var a)) return a; foreach (var v in m.V) a = Math.Max(a, v.X * v.X + v.Z * v.Z); return reach[m] = M.Sqrt(a); }
            void Place(MeshData m, float rad, float dx, float z, float sc, bool faceTrack = false, float sink = .15f)
            {
                Along(z, out var y, out var x);
                // Animals are placed first and need their room. Nobody walks through a house: it stands further out then.
                bool beast = m.V.Count == 0; float wide = beast ? rad : Math.Max(rad, Reach(m) * sc * .8f); for (int i = 0; i < 4 && !beast && !NoBeast(x + dx, z, wide); i++) dx += dx > 0 ? 3 : -3;
                float px = x + dx; if (Rich && HasRiver && M.Abs(dx - River(z)) < rad + Wide + 2.3f) return; if (M.Abs(dx) < rad + 13 && InCave(z)) return; if (Rocky && M.Abs(dx) > 17 && M.Abs(dx) < 29) return;
                for (int i = Math.Max(0, used.Count - 14); i < used.Count; i++) { var u = used[i]; float ddx = u.X - px, ddz = u.Z - z; if (ddx * ddx + ddz * ddz < (u.Y + rad) * (u.Y + rad) * .7f) return; }
                if (!NoBeast(px, z, wide)) return;
                // The cars of the night city need their streets.
                if (lv.World == 3 && M.Abs(M.Abs(dx) - 26) < 16) for (int i = -2; i <= 2; i++) if (M.Abs(M.Abs(px - TrackX(z + i * 2.5f)) - 26) < 3.4f + Reach(m) * sc * .72f) return;
                foreach (var g in lv.Guide) { if (M.Abs(g.P.Z - z) > rad + 14) continue; float ax = g.P.X - px, az = g.P.Z - z, need = rad + 8.2f; if (ax * ax + az * az < need * need) return; }
                if (lv.Forks.Count > 0 && !Apart(new Vector3(px, 0, z), Math.Max(rad * 1.2f + 1.5f, Reach(m) * sc + .3f))) return;
                foreach (var o in lv.Obstacles) if (M.Abs(o.F.P.Z - z) < 30 && o.Blocks(new Vector3(px, o.F.P.Y, z), rad)) return;
                // No house stands inside another, and no island inside a lighthouse.
                float body = 0; if (!beast) { if (!bodies.TryGetValue(m, out var own)) bodies[m] = own = Body(m, sc); body = own.X * sc; foreach (var o in bulks) { float ddx = o.X - px, ddz = o.Z - z, need = o.Y + body - .2f * Math.Min(o.Y, body); if (ddx * ddx + ddz * ddz < need * need) return; } bulks.Add(new Vector3(px, body, z)); }
                float yaw = faceTrack ? (dx > 0 ? -110 : 110) * M.Deg + r.Range(-.4f, .4f) : r.Range(0, 6.28f); (beast ? _pens : used).Add(new Vector3(px, rad, z)); _placed++;
                if (!beast && M.Abs(dx) < 34) { var b = bodies[m]; if (b.X * sc > .35f) _solids.Add(new Solid { P = new Vector3(px, Height(dx, z, y) - sink, z), R = b.X * sc, H = b.Y * sc }); }
                Chunk(z).Add(M.Abs(dx) > 30 ? ModelBank.Far(m) : m, new Vector3(px, Height(dx, z, y) - sink, z), M.AxisAngle(Vector3.UnitY, yaw), sc);
            }
            if (Rich) { RichProps(Get, Place, zEnd); return; }
            float gapZ = lv.World == 3 ? 4.5f : 3.6f;
            for (float z = lv.Guide[0].P.Z - 10; z < zEnd; z += gapZ, step++)
            {
                side = -side; int v = r.Range(0, 100); float near = side * r.Range(10f, 20f), mid = side * r.Range(16f, 34f), far = side * r.Range(30f, 60f);
                switch (lv.World)
                {
                    case 0:
                        if (v < 34) { int k = v % 6; Place(Get("ac" + k, () => Props.Acacia(k)), 2.6f, mid, z, r.Range(1.1f, 1.8f)); }
                        else if (v < 44) Place(Get("bao", Props.Baobab), 2.8f, mid, z, r.Range(1.2f, 1.9f));
                        else if (v < 50) Place(Get("gir", Props.Giraffe), 1.8f, near, z, r.Range(1.0f, 1.35f), true);
                        else if (v < 55) Place(Get("ele", Props.Elephant), 2.2f, near, z, r.Range(1.1f, 1.4f), true);
                        else if (v < 59) Place(Get("zeb", () => Props.For(MeshId.Zebra, 0)), 1.5f, near, z, 1.3f, true);
                        else if (v < 63) Place(Get("hut", Props.Hut), 2.4f, mid, z, r.Range(1.2f, 1.6f), true);
                        else if (v < 82) Place(Get("bush", () => Props.Bush(0x8DAA3E)), 1.1f, near, z, r.Range(.9f, 1.7f));
                        else Place(Get("rock", () => Props.Rock(0xB97A4E)), 1.2f, near, z, r.Range(.8f, 2.2f));
                        if (step % 3 == 0) Place(Get("ac1", () => Props.Acacia(1)), 3f, far, z, r.Range(1.6f, 2.4f));
                        break;
                    case 1:
                        if (v < 36) { int k = v % 4; Place(Get("isl" + k, () => Props.Island(k)), 4.6f, side * r.Range(14f, 34f), z, r.Range(.9f, 1.4f)); }
                        else if (v < 52) Place(Get("dhow", Props.Boat), 3.2f, mid, z, r.Range(1.1f, 1.6f), false, .5f);
                        else if (v < 64) Place(Get("fla", Props.Flamingo), .8f, near, z, 1.5f, true, .3f);
                        else if (v < 80) Place(Get("rk", () => Props.Rock(0x8C7B6A)), 1.4f, near, z, r.Range(1f, 2.4f), false, .4f);
                        if (step % 5 == 0) Place(Get("isl1", () => Props.Island(1)), 7f, far, z, r.Range(1.8f, 2.6f));
                        break;
                    case 2:
                        if (v < 34) { int k = v % 4; Place(Get("st" + k, () => Props.Stall(k)), 2.2f, near, z, r.Range(1.2f, 1.5f), true); }
                        else if (v < 50) { int k = v % 4; Place(Get("pa" + k, () => Props.Parasol(k)), 1.5f, near, z, r.Range(1.3f, 1.8f)); }
                        else if (v < 80) { int k = v % 5; Place(Get("ho" + k, () => Props.House(k)), 3.4f, mid, z, r.Range(1.1f, 1.7f), false); }
                        else if (v < 87) Place(Get("mon", Props.Monkey), .9f, near, z, 1.7f, true); else Place(Get("crt", () => Props.For(MeshId.Cart, 0)), 1.7f, near, z, 1.4f, true);
                        if (step % 3 == 0) { int k = (step / 3) % 5; Place(Get("ho" + k, () => Props.House(k)), 4.4f, far, z, r.Range(1.8f, 2.8f)); }
                        if (step % 9 == 4) { float s = Math.Min(lv.FinishS - 4, step * gapZ); var f = lv.At(s); int k = step % 6; bool clear = true; foreach (var o in lv.Obstacles) if (M.Abs(o.S - s) < 4) clear = false; if (clear) Chunk(f.P.Z).Add(Get("bu" + k, () => Props.Bunting(k)), f.P, M.AxisAngle(Vector3.UnitY, (float)Math.Atan2(f.F.X, f.F.Z)), 1.15f); }
                        break;
                    case 3:
                        { int k = v % 12; Place(Get("tw" + k, () => Props.Tower(k)), 3.6f, side * r.Range(13f, 22f), z, r.Range(1.1f, 1.7f), false, 0); int j = (v / 3) % 12; Place(Get("tw" + j, () => Props.Tower(j)), 4.4f, far, z, r.Range(1.6f, 2.6f), false, 0); }
                        if (step % 4 == 0) { float s = Math.Min(lv.FinishS - 4, step * gapZ); var f = lv.At(s); int k = step / 4 % 2; var g = Get("lamp" + k, () => Props.Lamp(k)); foreach (var q in new[] { -1, 1 }) Chunk(f.P.Z).Add(g, f.At(q * (f.W + 7.6f), -3.5f), M.AxisAngle(Vector3.UnitY, 0), 1.4f); }
                        break;
                    default:
                        if (v < 58) { int k = v % 3; Place(Get("pi" + k, () => Props.Pine(k)), 1.7f, v % 2 == 0 ? near : mid, z, r.Range(1.2f, 2.2f)); }
                        else if (v < 72) { int k = v % 3; Place(Get("ice" + k, () => Props.Ice(k)), 1.3f, near, z, r.Range(1.2f, 2.4f)); }
                        else if (v < 86) Place(Get("rk", () => Props.Rock(0x8F9CC4)), 1.4f, near, z, r.Range(1.2f, 2.8f)); else Place(Get("lob", () => { var q = Props.For(MeshId.LobeliaCore, 0); return q; }), 1f, near, z, 1.8f);
                        if (step % 2 == 0) { int k = step % 3; Place(Get("pi" + k, () => Props.Pine(k)), 2.6f, far, z, r.Range(2f, 3.2f)); }
                        break;
                }
            }
        }

        delegate void Placer(MeshData m, float rad, float dx, float z, float sc, bool faceTrack = false, float sink = .15f);
        void RichProps(Func<string, Func<MeshData>, MeshData> get, Placer place, float zEnd)
        {
            Legs(); Extras(); if (lv.World > 0) { OtherProps(get, place, zEnd); return; }
            var hut = get("hut", Props.Hut); int step = 0, side = 1; float z0 = lv.Guide[0].P.Z - 10; if (lv.Place != Place.Plain) { Places(get, place, zEnd); return; }
            int lastKind = -1; int Kind(int v) => v < 4 ? 0 : v < 8 ? 1 : 2; // never the same animal twice in a row
            // Animals first, so that nothing grows on top of them.
            void Animal(Beast k, Habit h, float rad, float dx, float z, float sc)
            {
                int before = _placed; place(new MeshData(), rad, dx, z, sc); if (_placed == before) return; float x = TrackX(z) + dx;
                Animals.Add(new Critter { Kind = k, Habit = h, Home = new Vector3(x, GroundAt(x, z), z), Yaw = (dx > 0 ? -1 : 1) * r.Range(.6f, 2.3f), Scale = sc, Phase = r.Range(0f, 1f), Side = r.Range(0, 2) * 2 - 1 });
            }
            for (float z = z0 + 22; z < zEnd - 60; z += 14, step++)
            {
                side = -side; int v = r.Range(0, 10); while (Kind(v) == lastKind) v = r.Range(0, 10); lastKind = Kind(v); float dx = side * r.Range(9.2f, 13.5f);
                if (v < 3) Animal(Beast.Elephant, Habit.Graze, 3f, dx, z, r.Range(1.05f, 1.3f)); else if (v < 4) Animal(Beast.Elephant, Habit.Wander, 5.4f, side * r.Range(12.5f, 16f), z, r.Range(1f, 1.2f));
                else if (v < 6) Animal(Beast.Giraffe, Habit.Graze, 2.4f, dx, z, r.Range(1.0f, 1.25f)); else if (v < 8) Animal(Beast.Giraffe, Habit.Wander, 5f, side * r.Range(12f, 16f), z, r.Range(.9f, 1.1f));
                else { Animal(Beast.Zebra, Habit.Graze, 2f, dx, z, 1.3f); Animal(Beast.Zebra, Habit.Wander, 4.6f, side * r.Range(15f, 18f), z + 5, 1.2f); }
            }
            // One herd that runs beside the ball, and a few birds in the sky.
            { float z = lv.Guide[lv.Guide.Count / 4].P.Z; int q = r.Range(0, 2) * 2 - 1; for (int i = 0; i < 4; i++) Animals.Add(new Critter { Kind = Beast.Zebra, Habit = Habit.Herd, Home = new Vector3(q * (6.1f + (i & 1) * 1.7f), 0, z + 22 + i * 2.3f), Phase = i * .23f, Scale = 1.1f - i * .04f }); }
            for (float z = z0 + 45; z < zEnd; z += 75) for (int i = 0; i < 4; i++) Animals.Add(new Critter { Kind = Beast.Bird, Habit = Habit.Fly, Home = new Vector3(TrackX(z) + 6, SkyAt(z), z), Phase = i * .21f, Scale = 2.0f, Side = 1 });
            for (float z = z0; z < zEnd; z += 3.1f, step++)
            {
                side = -side; int v = r.Range(0, 100); float near = side * r.Range(9.5f, 17f), mid = side * r.Range(15f, 30f), far = side * r.Range(30f, 62f);
                if (v < 40) place(ModelBank.Get("acacia" + v % 3), 2.7f, mid, z, r.Range(1.05f, 1.6f)); else if (v < 47) place(ModelBank.Get("baobab"), 2.9f, mid, z, r.Range(1.0f, 1.5f)); else if (v < 52) place(hut, 2.6f, mid, z, r.Range(1.3f, 1.6f), true);
                else if (v < 80) place(ModelBank.Get("bush" + v % 2), 1.1f, near, z, r.Range(.8f, 1.6f)); else place(ModelBank.Get("rock" + v % 3), 1.2f, near, z, r.Range(.7f, 2.0f), false, .1f);
                if (step % 3 == 0) place(ModelBank.Get("acaciafar" + step % 2), 3f, far, z, r.Range(1.5f, 2.2f));
            }
            if (th.Stars) NightLamps();
        }

        /// <summary>What stands beside the track in the special places of the first world.</summary>
        void Places(Func<string, Func<MeshData>, MeshData> get, Placer place, float zEnd)
        {
            int side = 1, step = 0; float z0 = lv.Guide[0].P.Z - 10; MeshData B(string n) => ModelBank.Get(n); bool calm = !th.Rain && !th.Stars; var hut = get("hut", Props.Hut);
            void Animal(Beast k, Habit h, float rad, float dx, float z, float sc)
            { int before = _placed; place(new MeshData(), rad, dx, z, sc); if (_placed == before) return; float x = TrackX(z) + dx; Animals.Add(new Critter { Kind = k, Habit = h, Home = new Vector3(x, GroundAt(x, z), z), Yaw = (dx > 0 ? -1 : 1) * r.Range(.6f, 2.3f), Scale = sc, Phase = r.Range(0f, 1f), Side = r.Range(0, 2) * 2 - 1 }); }
            if (calm && !Is(Place.Cave)) for (float z = z0 + 45; z < zEnd; z += 75) for (int i = 0; i < 4; i++) Animals.Add(new Critter { Kind = Beast.Bird, Habit = Habit.Fly, Home = new Vector3(TrackX(z) + 6, SkyAt(z), z), Phase = i * .21f, Scale = 2.0f, Side = 1 });
            switch (lv.Place)
            {
                case Place.River:
                    // Birds that stand in the shallow water, islands with palms, stones and lily pads.
                    for (float z = z0 + 20; z < zEnd - 40; z += 13, side = -side) { float x = TrackX(z) + side * r.Range(9f, 14f); for (int i = 0; i < 3; i++) Animals.Add(new Critter { Kind = Beast.Flamingo, Habit = Habit.Graze, Home = new Vector3(x + i * 1.3f * side, GroundAt(TrackX(z), z) + 1.0f, z + i * 1.1f), Yaw = r.Range(0f, 6f), Scale = 1.5f, Phase = r.Range(0f, 1f), Side = 1 }); _pens.Add(new Vector3(x + 1.3f * side, 1.9f, z + 1.1f)); }
                    var lily = get("lily", () => { var m = new MeshData(); for (int i = 0; i < 5; i++) { m.Push().Move(M.Cos(i * 1.3f) * 1.3f, 0, M.Sin(i * 1.3f) * 1.3f).Cyl(.75f - i * .08f, .7f - i * .08f, .06f, i % 2 == 0 ? 0x4FA84A : 0x3C8F4E, 9); if (i % 2 == 0) m.Move(0, .08f, 0).Cyl(.08f, .3f, .22f, 0xFF8AC0, 7).Move(0, .1f, 0).Ball(.12f, 0xFFE27A, 6); m.Pop(); } return m; });
                    for (float z = z0; z < zEnd; z += 5.5f, side = -side, step++)
                    {
                        float x = TrackX(z) + side * r.Range(7f, 17f), y = GroundAt(TrackX(z), z); Along(z, out var gy, out _); if (step % 2 == 0) Chunk(z).Add(lily, new Vector3(x, gy + Water + .03f, z), M.AxisAngle(Vector3.UnitY, r.Range(0f, 6f)), r.Range(.8f, 1.3f));
                        if (step % 5 == 1) { var at = new Vector3(TrackX(z) + side * r.Range(15f, 20f), gy + Water - .25f, z); var turn = M.AxisAngle(Vector3.UnitY, r.Range(0f, 6f)); if (Apart(at, 5) && NoBeast(at.X, z, 3.8f)) Chunk(z).Add(get("isl" + step % 3, () => Props.IslandOf(step % 3)), at, turn, .75f); } if (step % 5 == 3) { float big = r.Range(1.2f, 2.2f); if (NoBeast(x, z + 2, big)) Chunk(z).Add(B("rock" + step % 3), new Vector3(x, gy + Water - .5f, z + 2), M.AxisAngle(Vector3.UnitY, step), big); }
                        place(B("palm" + step % 2), 1.6f, side * r.Range(27f, 40f), z, r.Range(1.3f, 1.8f)); place(B("bush" + step % 2), 1.2f, -side * r.Range(26f, 32f), z, r.Range(1.2f, 2f)); if (step % 3 == 0) place(B("acacia" + step % 3), 3f, -side * r.Range(32f, 56f), z, r.Range(1.4f, 2f));
                    }
                    break;
                case Place.Village:
                    for (float z = z0 + 26; z < zEnd - 60; z += 27, side = -side) { if (step++ % 2 == 0) Animal(Beast.Camel, Habit.Graze, 2f, side * r.Range(9.8f, 13f), z, 1.15f); else for (int i = 0; i < 2; i++) Animal(Beast.Monkey, Habit.Graze, 1f, side * (9.6f + i * 2), z + i, 1.4f); }
                    for (float z = z0; z < zEnd; z += 4.4f, side = -side, step++)
                    {
                        int v = r.Range(0, 100); if (v < 46) place(hut, 2.7f, side * r.Range(12f, 20f), z, r.Range(1.4f, 2.0f), true); else if (v < 66) { int k = v % 4; place(get("st" + k, () => Props.Stall(k)), 2.2f, side * r.Range(9.8f, 13f), z, r.Range(1.25f, 1.5f), true); }
                        else if (v < 76) { int k = v % 4; place(get("pa" + k, () => Props.Parasol(k)), 1.5f, side * r.Range(9.8f, 14f), z, 1.6f); } else if (v < 84) place(get("potp", () => { var m = new MeshData(); for (int i = 0; i < 4; i++) m.Push().Move(i % 2 * .9f, .42f, i / 2 * .9f).Add(Props.For(MeshId.Pot, i % 3)).Pop(); return m; }), 1.2f, side * r.Range(9.6f, 12f), z, 1.4f); else place(B("acacia" + v % 3), 2.7f, side * r.Range(17f, 28f), z, r.Range(1.2f, 1.6f));
                        if (step % 2 == 0) place(hut, 3f, -side * r.Range(24f, 44f), z, r.Range(1.6f, 2.4f)); if (step % 5 == 0) place(B("baobab"), 3.4f, side * r.Range(26f, 46f), z, r.Range(1.4f, 2f));
                    }
                    break;
                case Place.Forest:
                    for (float z = z0 + 24; z < zEnd - 60; z += 18, side = -side) { int v = r.Range(0, 3); if (v == 0) Animal(Beast.Elephant, Habit.Graze, 3f, side * r.Range(9.6f, 12f), z, 1.15f); else if (v == 1) Animal(Beast.Gorilla, Habit.Graze, 1.3f, side * r.Range(9.2f, 11f), z, 1.5f); else for (int i = 0; i < 2; i++) Animal(Beast.Monkey, Habit.Graze, 1f, side * (9.4f + i * 2.2f), z + i, 1.5f); }
                    for (float z = z0; z < zEnd; z += 2.3f, side = -side, step++)
                    {
                        int v = r.Range(0, 100); if (v < 34) place(B("baobab"), 2.9f, side * r.Range(12f, 26f), z, r.Range(1.1f, 1.8f)); else if (v < 56) place(B("acacia" + v % 3), 2.6f, side * r.Range(13f, 30f), z, r.Range(1.2f, 1.8f)); else if (v < 70) place(B("palm" + v % 2), 1.6f, side * r.Range(10f, 24f), z, r.Range(1.3f, 1.9f)); else place(B("bush" + v % 2), 1.2f, side * r.Range(9.4f, 16f), z, r.Range(1.1f, 2.1f));
                        if (step % 2 == 0) place(B("acaciafar" + step / 2 % 2), 3f, -side * r.Range(30f, 58f), z, r.Range(1.9f, 2.7f));
                    }
                    break;
                default:
                    // Canyon: dry bushes and rocks at the bottom, trees on the rim.
                    for (float z = z0 + 26; z < zEnd - 60; z += 24, side = -side) if (!InCave(z)) { if (r.Range(0, 2) == 0) Animal(Beast.Camel, Habit.Graze, 2f, side * r.Range(9.4f, 12f), z, 1.2f); else Animal(Beast.Rhino, Habit.Graze, 2.4f, side * r.Range(9.8f, 12f), z, 1f); }
                    for (float z = z0; z < zEnd; z += 3.4f, side = -side, step++)
                    {
                        int v = r.Range(0, 100); if (v < 45) place(B("rock" + v % 3), 1.4f, side * r.Range(9.6f, 15f), z, r.Range(1f, 2.6f), false, .2f); else if (v < 72) place(B("bush" + v % 2), 1.1f, side * r.Range(9.4f, 15f), z, r.Range(.8f, 1.4f)); else if (v < 82) place(B("seastack"), 2f, side * r.Range(12f, 15f), z, r.Range(1.1f, 1.7f), false, .6f); place(B("acacia" + step % 3), 2.8f, -side * r.Range(30f, 40f), z, r.Range(1.2f, 1.9f)); if (step % 3 == 0) place(B("baobab"), 3f, side * r.Range(31f, 52f), z, r.Range(1.4f, 2.2f));
                    }
                    break;
            }
            if (th.Stars && !Is(Place.Cave)) NightLamps();
        }
        /// <summary>A pair of lamps every 20 steps. Where something is in the way they stand a little before or behind it.</summary>
        void NightLamps()
        {
            bool Free(float s)
            {
                if (s < 6 || s > lv.FinishS - 2) return false; var f = lv.At(s); foreach (var (a, b) in lv.Gaps) if (s > a - 2 && s < b + 2) return false;
                foreach (var o in lv.Obstacles) if (M.Abs(o.S - s) < 3.5f) return false; return true;
            }
            bool Side(float s, int q) { var f = lv.At(s); var p = f.At(q * (f.W + 1), 0); return Beside(p, .7f) && !Blocked(p, .3f) && !_poles.Exists(o => (o - p).Length() < 2); }
            var looks = new[] { Props.Lamp(0), Props.Lamp(1) }; int n = 0; for (float at = 10; at < lv.FinishS; at += 20, n++)
            {
                // The first place with room on both sides, or else on one.
                float best = -1; int most = 0; foreach (float off in new[] { 0f, 3, -3, 6, -6 }) { if (most == 2 || !Free(at + off)) continue; int k = (Side(at + off, -1) ? 1 : 0) + (Side(at + off, 1) ? 1 : 0); if (k > most) { most = k; best = at + off; } }
                if (most > 0) for (int q = -1; q <= 1; q += 2) if (Side(best, q)) { var f = lv.At(best); Chunk(f.P.Z).Add(looks[n % 2], f.At(q * (f.W + 1), -.9f), Quaternion.Identity, .95f); }
            }
        }

        void OtherProps(Func<string, Func<MeshData>, MeshData> get, Placer place, float zEnd)
        {
            int side = 1, step = 0, w = lv.World; float z0 = lv.Guide[0].P.Z - 10; MeshData B(string n) => ModelBank.Get(n);
            void Animal(Beast k, Habit h, float rad, float dx, float z, float sc, float lift = 0)
            {
                int before = _placed; place(new MeshData(), rad, dx, z, sc); if (_placed == before) return; float x = TrackX(z) + dx; Animals.Add(new Critter { Kind = k, Habit = h, Home = new Vector3(x, GroundAt(x, z) + lift, z), Yaw = (dx > 0 ? -1 : 1) * r.Range(.6f, 2.3f), Scale = sc, Phase = r.Range(0f, 1f), Side = r.Range(0, 2) * 2 - 1 });
            }
            // Animals
            if (w == 1) for (float z = z0 + 30; z < zEnd - 60; z += 21, side = -side) { int v = r.Range(0, 3); if (v < 2) { bool free = true; for (int i = -1; i <= 1; i++) free &= Apart(new Vector3(TrackX(z) + side * 9.5f, 0, z + i * 5), 3.6f); if (free) for (int i = 0; i < 2; i++) Animals.Add(new Critter { Kind = Beast.Dolphin, Habit = Habit.Leap, Home = new Vector3(TrackX(z) + side * (9.5f + i * 2.6f), GroundAt(TrackX(z), z), z + i * 2), Phase = z * .017f + i * .09f, Scale = 1.25f, Side = 1 }); if (free) for (int i = -2; i <= 2; i++) _pens.Add(new Vector3(TrackX(z) + side * 10.8f, 2.2f, z + 1 + i * 2.4f)); } else for (int i = 0; i < 3; i++) Animal(Beast.Flamingo, Habit.Graze, .5f, side * (9.4f + i * 1.7f), z + i * 1.9f, 1.25f, -.3f); }
            if (w == 2) for (float z = z0 + 24; z < zEnd - 60; z += 17, side = -side) { int v = r.Range(0, 10); if (v < 3) Animal(Beast.Camel, Habit.Graze, 2f, side * r.Range(9.6f, 13f), z, 1.2f); else if (v < 6) Animal(Beast.Camel, Habit.Wander, 4.8f, side * r.Range(13f, 16f), z, 1.15f); else for (int i = 0; i < 2; i++) Animal(Beast.Monkey, i == 0 ? Habit.Graze : Habit.Wander, i == 0 ? .8f : 4.2f, side * (9.2f + i * 5), z + i * 3, 1.35f); }
            if (w == 4) for (float z = z0 + 24; z < zEnd - 60; z += 19, side = -side) { int v = r.Range(0, 10); if (v < 4) { Animal(Beast.Gorilla, Habit.Graze, 1.2f, side * r.Range(9f, 12f), z, 1.6f); Animal(Beast.Gorilla, Habit.Wander, 4.6f, side * r.Range(14f, 17f), z + 5, 1.35f); } else if (v < 7) Animal(Beast.Gorilla, Habit.Wander, 4.6f, side * r.Range(12f, 16f), z, 1.7f); else Animal(Beast.Elephant, Habit.Graze, 3f, side * r.Range(10f, 14f), z, 1.15f); }
            if (w != 3) for (float z = z0 + 45; z < zEnd; z += 75) for (int i = 0; i < 4; i++) Animals.Add(new Critter { Kind = Beast.Bird, Habit = Habit.Fly, Home = new Vector3(TrackX(z) + 6, SkyAt(z), z), Phase = i * .21f, Scale = 2.0f, Side = 1 });
            float gap = w == 3 ? 6f : w == 1 ? 6.4f : w == 2 ? 5f : 3.6f;
            for (float z = z0; z < zEnd; z += gap, step++)
            {
                side = -side; int v = r.Range(0, 100); float near = side * r.Range(10f, 19f), mid = side * r.Range(16f, 34f), far = side * r.Range(32f, 62f);
                switch (w)
                {
                    case 1:
                        if (v < 42) { int k = v % 6; place(get("isl" + k, () => Props.IslandOf(k)), 4.8f, side * r.Range(14f, 34f), z, r.Range(.95f, 1.4f)); } else if (v < 62) place(B("seastack"), 2.4f, mid, z, r.Range(1f, 2f), false, .6f); else if (v < 82) place(get("dhow", Props.Boat), 3.2f, mid, z, r.Range(1.1f, 1.6f), false, .5f); else place(B("rock" + v % 3), 1.4f, near, z, r.Range(1f, 2.2f), false, .4f);
                        if (step % 7 == 2) place(get("light", () => { var m = new MeshData(); m.Add(B("island")); m.Push().Move(0, .8f, 0).Add(Props.Lighthouse()).Pop(); return m; }), 6f, side * r.Range(24f, 40f), z, 1.3f); if (step % 3 == 0) place(get("isl1", () => Props.IslandOf(1)), 7f, far, z, r.Range(1.7f, 2.5f)); break;
                    case 2:
                        if (v < 32) { int k = v % 4; place(get("st" + k, () => Props.Stall(k)), 2.2f, near, z, r.Range(1.25f, 1.5f), true); } else if (v < 42) { int k = v % 4; place(get("pa" + k, () => Props.Parasol(k)), 1.5f, near, z, r.Range(1.4f, 1.9f)); }
                        else if (v < 70) { int k = v % 5; place(get("ho" + k, () => Props.House(k)), 3.4f, mid, z, r.Range(1.1f, 1.7f)); } else if (v < 80) place(B("palm" + v % 2), 1.5f, near, z, r.Range(1.2f, 1.7f)); else if (v < 88) place(B("acacia" + v % 3), 2.7f, mid, z, r.Range(1.1f, 1.5f)); else if (v < 95) place(get("drm", () => Props.For(MeshId.Drum, 0)), 1.4f, near, z, r.Range(1.3f, 1.9f), false, 0); else place(get("crt", () => Props.For(MeshId.Cart, 0)), 1.7f, near, z, 1.4f, true);
                        if (step % 3 == 0) { int k = step / 3 % 5; place(get("hf" + k, () => Props.House(k, true)), 4.4f, far, z, r.Range(1.8f, 2.8f)); } break;
                    case 3:
                        { int k = v % 8; place(get("tw" + k, () => Props.Tower(k)), 3.4f, side * r.Range(12.5f, 18f), z, r.Range(1.0f, 1.3f), false, 0); int j = (v / 3) % 8; place(get("tf" + j, () => Props.Tower(j, true)), 4.6f, side * r.Range(36f, 60f), z, r.Range(1.6f, 2.4f), false, 0); } break;
                    default:
                        if (v < 56) place(B("pine" + v % 2), 1.7f, v % 3 == 0 ? near : mid, z, r.Range(1.2f, 2.1f)); else if (v < 68) { int k = v % 3; place(get("ice" + k, () => Props.Ice(k)), 1.3f, near, z, r.Range(1.2f, 2.2f)); } else if (v < 88) place(B("snowrock"), 1.3f, near, z, r.Range(1f, 2.4f)); else place(get("cab", Props.Cabin), 3f, mid, z, r.Range(1.2f, 1.5f), true);
                        if (step % 2 == 0) place(B("pine" + step / 2 % 2), 2.6f, far, z, r.Range(1.9f, 3f)); break;
                }
            }
            if (w == 3) NightLamps();
        }

        /// <summary>The far background that travels with the camera, centred on the origin.</summary>
        public static MeshData Backdrop(Theme t, int world)
        {
            var m = new MeshData(); if (ModelBank.Loaded) return PaintedSky(t, world);
            // Sky dome in soft bands.
            int n = 14; for (int i = 0; i < n; i++)
            {
                float a0 = M.Lerp(-12, 90, i / (float)n) * M.Deg, a1 = M.Lerp(-12, 90, (i + 1) / (float)n) * M.Deg; const float R = 400;
                int S(float a) { float k = M.Clamp01(a / (75 * M.Deg)); return k < .28f ? Col.Mix(t.SkyLow, t.SkyMid, k / .28f) : Col.Mix(t.SkyMid, t.SkyTop, (k - .28f) / .72f); }
                for (int s = 0; s < 24; s++)
                {
                    float b0 = s * M.PI / 12, b1 = (s + 1) * M.PI / 12; Vector3 P(float a, float b) => new Vector3(R * M.Cos(a) * M.Sin(b), R * M.Sin(a), R * M.Cos(a) * M.Cos(b));
                    int v = m.V.Count; Vector3 p0 = P(a0, b0), p1 = P(a1, b0), p2 = P(a1, b1), p3 = P(a0, b1);
                    foreach (var (p, a) in new[] { (p0, a0), (p1, a1), (p2, a1), (p3, a0) }) m.Raw(p, -M.Norm(p), S(a), Vector2.Zero);
                    m.T.AddRange(new[] { v, v + 1, v + 2, v, v + 2, v + 3 });
                }
            }
            // Sun or moon.
            { float az = 14 * M.Deg, el = (world == 0 ? 13 : world == 3 ? 24 : 26) * M.Deg; var d = new Vector3(M.Cos(el) * M.Sin(az), M.Sin(el), M.Cos(el) * M.Cos(az)); var r = M.Norm(Vector3.Cross(Vector3.UnitY, d)); var u = Vector3.Cross(d, r);
              foreach (var (rad, c, dist) in new[] { (34f, Col.Mix(t.Sun, t.SkyMid, .55f), 392f), (22f, t.Sun, 388f) }) for (int i = 0; i < 24; i++) { float a = i * M.PI / 12, b = (i + 1) * M.PI / 12; var o = d * dist; m.Face(o, o + (r * M.Cos(b) + u * M.Sin(b)) * rad, o + (r * M.Cos(a) + u * M.Sin(a)) * rad, c); } }
            var q = new Rng((uint)world + 3);
            if (world == 3) for (int i = 0; i < 70; i++) { float az = q.Range(0, 6.28f), el = q.Range(.25f, 1.3f); var d = new Vector3(M.Cos(el) * M.Sin(az), M.Sin(el), M.Cos(el) * M.Cos(az)); var r = M.Norm(Vector3.Cross(Vector3.UnitY, d)); var u = Vector3.Cross(d, r); float s = q.Range(.6f, 1.5f); var o = d * 386; m.Quad(o - r * s, o + u * s, o + r * s, o - u * s, 0xFFF3D0); }
            else for (int i = 0; i < 9; i++) { float az = i * .7f + q.Range(-.2f, .2f), el = q.Range(.2f, .5f); m.Push().Move(330 * M.Sin(az), 330 * M.Sin(el), 330 * M.Cos(az)).Turn(0, az / M.Deg, 0); int c = Col.Mix(0xFFFFFF, t.SkyLow, world == 0 ? .45f : .15f); for (int k = 0; k < 4; k++) m.Push().Move(k * 15 - 22, k % 2 * 4, 0).Size(14, 6 + k % 2 * 4, 4).Ball(1, c, 9).Pop(); m.Pop(); }
            // Distant hills, islands, houses, towers or peaks.
            for (int i = 0; i < 16; i++)
            {
                float az = i * 22.5f + q.Range(-7f, 7f), s = q.Range(.8f, 1.5f); m.Push().Turn(0, az, 0).Move(0, -26, 300);
                int hz = Col.Mix(t.SkyLow, t.Fog, .5f);
                if (world == 4) m.Size(2.1f * s, 2.4f * s, 1.3f).Add(Props.Mountain(Col.Mix(0x7F8FC4, hz, .35f), 0xF6F9FF)); else if (world == 0) m.Size(2.4f * s, 1.05f * s, 1).Add(Props.Mountain(Col.Mix(0xB5643C, hz, .55f), Col.Mix(0xB5643C, hz, i == 1 ? .15f : .5f)));
                else if (world == 1) m.Size(1.8f * s, .75f * s, 1).Add(Props.Mountain(Col.Mix(0x3E9C7A, hz, .5f), Col.Mix(0x4FB08A, hz, .45f))); else if (world == 2) m.Size(2.2f * s, .8f * s, 1).Add(Props.Mountain(Col.Mix(0xC47A4A, hz, .5f), Col.Mix(0xD08A55, hz, .45f)));
                else for (int k = 0; k < 6; k++) { float h = 40 + q.Range(0f, 70f); m.Push().Move(k * 19 - 48, h / 2, 0).Box(15, h, 8, Col.Mix(0x2D1B6E, t.SkyMid, .35f), 0).Pop(); }
                m.Pop();
            }
            return m;
        }
        /// <summary>A painted sky with a soft glow around the sun, big clouds, and rows of hills below a snowy mountain.</summary>
        static MeshData PaintedSky(Theme t, int world)
        {
            var m = new MeshData(); var up = Vector3.UnitY; Vector3 Dir(float az, float el) => new Vector3(M.Cos(el) * M.Sin(az), M.Sin(el), M.Cos(el) * M.Cos(az)); var sun = world == 3 ? Dir(20 * M.Deg, 17 * M.Deg) : Dir(-21 * M.Deg, t.SkySun * M.Deg); int halo = world == 3 ? 0x8A5AD0 : t.Stars ? 0x6A7CD0 : (t.Cast != 0xFFFFFF) ? Col.Mix(t.Sun, t.SkyLow, .35f) : 0xFFF4D6; float shine = t.Rain ? .25f : 1; int Tn(int c) => Col.Mix(Col.Times(c, t.Cast), t.Fog, t.Haze);
            // Under the horizon the sky has the colour in which the land ends, or a gap would show behind a high track.
            const int NA = 48, NE = 22; for (int i = 0; i <= NE; i++) for (int s = 0; s <= NA; s++)
            {
                float k = i / (float)NE, el = (i == 0 ? -65 : M.Lerp(-14, 90, k * k * .7f + k * .3f)) * M.Deg, under = M.Smooth(-el / (5 * M.Deg)); var d = Dir(s * 2 * M.PI / NA, el); float h = M.Clamp01(el / (46 * M.Deg)); int c = h < .2f ? Col.Mix(t.SkyLow, t.SkyMid, M.Smooth(h / .2f)) : Col.Mix(t.SkyMid, t.SkyTop, M.Smooth((h - .2f) / .8f));
                float g = Math.Max(0, Vector3.Dot(d, sun)); c = Col.Mix(c, halo, ((float)Math.Pow(g, 14) * .4f + (float)Math.Pow(g, 80) * .5f) * shine); c = Col.Mix(c, t.Fog, under); int v = m.Raw(d * 420, -d, c, Vector2.Zero); if (i < NE && s < NA) m.T.AddRange(new[] { v, v + NA + 1, v + NA + 2, v, v + NA + 2, v + 1 });
            }
            if (!t.Rain) { var r = M.Norm(Vector3.Cross(up, sun)); var u = Vector3.Cross(sun, r); int o = m.Raw(sun * 400, -sun, 0xFFFFF2, Vector2.Zero); for (int i = 0; i <= 28; i++) { float a = i * 2 * M.PI / 28; m.Raw(sun * 400 + (r * M.Cos(a) + u * M.Sin(a)) * (world == 3 ? 24 : t.SkySun < 10 ? 30 : 19), -sun, t.SkySun < 10 ? 0xFFD98A : 0xFFF6C8, Vector2.Zero); if (i > 0) m.T.AddRange(new[] { o, o + i + 1, o + i }); } }
            // Rows of hills, each one paler than the row in front of it.
            void Hills(float R, float low, Func<float, float> high, int top, int foot, int n)
            {
                top = Tn(top); foot = Tn(foot); int b = m.V.Count; for (int i = 0; i <= n; i++) { float a = i * 2 * M.PI / n; var d = new Vector3(M.Sin(a), 0, M.Cos(a)); float h = high(a); m.Raw(d * R + up * low, -d, foot, Vector2.Zero); m.Raw(d * R + up * M.Lerp(low, h, .55f), -d, Col.Mix(foot, top, .6f), Vector2.Zero); m.Raw(d * R + up * h, -d, top, Vector2.Zero); }
                for (int i = 0; i < n; i++) for (int k = 0; k < 2; k++) { int v = b + i * 3 + k; m.T.AddRange(new[] { v, v + 1, v + 4, v, v + 4, v + 3 }); }
            }
            float Hn(float a, float f, float p) => M.Sin(a * f + p) * .5f + M.Sin(a * (f * 2 + 1) + p * 3) * .28f + M.Sin(a * (f * 5 + 2) + p) * .12f;
            float Jag(float a, float f, float p) => M.Abs(M.Frac(a * f / 6.2832f + p) * 2 - 1) * .7f + M.Abs(M.Frac(a * f * 2.3f / 6.2832f + p * 3) * 2 - 1) * .3f;
            switch (world)
            {
                case 0: Hills(396, -30, a => 34 + 15 * Hn(a, 5, 1), 0xA9C3DC, 0xF3E3C2, 120); Peak(m, 9 * M.Deg, 385, 70, t); Hills(370, -30, a => 14 + 13 * Hn(a, 7, 2.4f), 0x9DB68C, 0xF2DFAC, 120); Hills(345, -30, a => 1 + 9 * Hn(a, 9, 4), 0xB4B056, 0xEBD08A, 120); break;
                case 1: Hills(390, -40, a => -1 + 26 * Math.Max(0, Hn(a, 4, .6f)), 0x8CC3D6, 0xD6F2F6, 160); Hills(360, -40, a => -5 + 22 * Math.Max(0, Hn(a, 6, 2.9f) - .1f), 0x5FAE8E, 0xCDEFEA, 160); break;
                case 2: Hills(396, -30, a => 30 + 14 * Hn(a, 5, 2), 0xC9B8C4, 0xFFE2B4, 120); Hills(370, -30, a => 13 + 10 * Hn(a, 7, 1.4f), 0xDDA982, 0xFFDFA8, 120); Town(m, 350, 0xE2B07C, 0xF7D7A0, 9, 17); break;
                case 3: Town(m, 390, 0x4A2A88, 0x6A348E, 26, 58); Town(m, 350, 0x32206E, 0x542880, 14, 38); Stars(m); break;
                default: Hills(396, -30, a => 26 + 46 * Jag(a, 9, .2f), 0xC2D3F0, 0xE8EEFB, 180); Peak(m, 6 * M.Deg, 385, 104, t); Hills(365, -30, a => 9 + 26 * Jag(a, 13, .5f), 0xA9C0E6, 0xE4ECFB, 180); Hills(345, -30, a => 2 + 9 * Hn(a, 9, 4), 0xF1F6FF, 0xE2EAFA, 120); break;
            }
            if (world == 3) return m; if (t.Stars) Stars(m);
            // Clouds: white above, warm below.
            var q = new Rng(9); for (int i = 0; i < 13; i++)
            {
                float az = i == 0 ? -.13f : i == 1 ? .36f : i * .483f + q.Range(-.12f, .12f), el = i == 0 ? .185f : i == 1 ? .235f : i % 3 == 0 ? q.Range(.34f, .5f) : q.Range(.15f, .27f), size = i == 0 ? .6f : i == 1 ? .75f : q.Range(.62f, 1.1f); var d = Dir(az, el); var r = M.Norm(Vector3.Cross(up, d)); int puffs = q.Range(5, 8);
                for (int k = 0; k < puffs; k++)
                {
                    float x = (k - (puffs - 1) * .5f) / puffs * 2; var c = d * (350 + k % 2 * 4) + r * (x * 34 * size) + up * (q.Range(-1f, 3f) + (1 - x * x) * 5 * size); float R = (13 - 7 * x * x + q.Range(-1.5f, 1.5f)) * size; int b = m.V.Count; const int A = 9, E = 5;
                    for (int e = 0; e <= E; e++) for (int s = 0; s <= A; s++) { float th = e * M.PI / E - M.PI / 2, ph = s * 2 * M.PI / A; var n = new Vector3(M.Cos(th) * M.Sin(ph), M.Sin(th), M.Cos(th) * M.Cos(ph)); float w = M.Smooth(n.Y * .6f + .55f); int col = Col.Mix(0xF3CFB4, 0xFFFFFF, w); col = Col.Mix(col, 0xBFE2F4, .22f * (1 - w) + .06f); if ((t.Cast != 0xFFFFFF)) col = Col.Mix(Tn(col), t.SkyMid, .25f); var p = n * R; p.Y *= n.Y < 0 ? .32f : .78f; m.Raw(c + p, n, col, Vector2.Zero); if (e < E && s < A) { int v = b + e * (A + 1) + s; m.T.AddRange(new[] { v, v + A + 1, v + A + 2, v, v + A + 2, v + 1 }); } }
                }
            }
            return m;
        }
        /// <summary>Roofs and towers far away.</summary>
        static void Town(MeshData m, float R, int top, int foot, float low, float high)
        {
            var q = new Rng((uint)R); for (float a = 0; a < 6.28f;) { float w = q.Range(.03f, .085f), h = M.Lerp(low, high, q.Range(0f, 1f) * q.Range(0f, 1f)); Vector3 P(float x, float y) => new Vector3(M.Sin(x) * R, y, M.Cos(x) * R); int c = Col.Mix(top, foot, q.Range(0f, .25f)); var n = -Vector3.UnitZ; int v = m.Raw(P(a, -30), n, foot, Vector2.Zero); m.Raw(P(a, h), n, c, Vector2.Zero); m.Raw(P(a + w, h), n, c, Vector2.Zero); m.Raw(P(a + w, -30), n, foot, Vector2.Zero); m.T.AddRange(new[] { v, v + 1, v + 2, v, v + 2, v + 3 }); a += w * q.Range(.85f, 1f);
                if (high > 30) for (float y = 2; y < h - 3; y += 4) for (float x = a - w * .8f; x < a - w * .2f; x += .011f) if (q.Chance(.35f)) { float d = R - 3; Vector3 L(float u, float t) => new Vector3(M.Sin(u) * d, t, M.Cos(u) * d); int k = m.Raw(L(x, y), n, 0xFFC96A, Vector2.Zero); m.Raw(L(x, y + 1.7f), n, 0xFFC96A, Vector2.Zero); m.Raw(L(x + .005f, y + 1.7f), n, 0xFFC96A, Vector2.Zero); m.Raw(L(x + .005f, y), n, 0xFFC96A, Vector2.Zero); m.T.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 }); } }
        }
        static void Stars(MeshData m)
        {
            var q = new Rng(4); for (int i = 0; i < 260; i++)
            {
                float az = q.Range(0f, 6.28f), el = q.Range(.12f, 1.4f), s = q.Range(.45f, 1.35f) * (i % 9 == 0 ? 1.7f : 1); var d = new Vector3(M.Cos(el) * M.Sin(az), M.Sin(el), M.Cos(el) * M.Cos(az)); var r = M.Norm(Vector3.Cross(Vector3.UnitY, d)); var u = Vector3.Cross(d, r); var c = d * 405; int k = i % 4 == 0 ? 0xFFE9B0 : i % 4 == 1 ? 0xCFE8FF : 0xFFFFFF;
                int v = m.V.Count; for (int j = 0; j < 8; j++) { float a = -j * M.PI / 4; m.Raw(c + (r * M.Cos(a) + u * M.Sin(a)) * (s * .8f), -d, k, Vector2.Zero); if (j > 1) m.T.AddRange(new[] { v, v + j - 1, v + j }); }
            }
        }
        /// <summary>The snowy summit where the journey ends.</summary>
        static void Peak(MeshData m, float az, float R, float tall, Theme t)
        {
            const int N = 72; float W = 31 * M.Deg; int b = m.V.Count; float[] rows = { 0, .3f, .55f, .74f, .78f, .9f, 1 };
            for (int i = 0; i <= N; i++)
            {
                float x = i / (float)N * 2 - 1, a = az + x * W, ax = M.Abs(x), h = tall * M.Smooth(M.Clamp01((1 - ax) / .82f)) * (1 - .06f * M.Sin(x * 9)) + 3 * M.Sin(x * 23) * M.Clamp01(.5f - ax) * 2; var d = new Vector3(M.Sin(a), 0, M.Cos(a)); float rib = M.Sin(x * 31 + 2 * M.Sin(x * 11)) * .5f + .5f, snow = tall * .7f + 6 * M.Sin(x * 37 + 1) * M.Sin(x * 17);
                for (int k = 0; k < rows.Length; k++) { float y = rows[k] * h; if (k == 3) y = Math.Min(h, snow); if (k == 4) y = Math.Min(h, snow + 1.5f); int c = k >= 4 && y >= snow ? Col.Mix(0xC9DBF2, 0xFFFFFF, x < 0 ? .75f + rib * .25f : rib * .7f) : Col.Mix(Col.Mix(0x7C93BC, 0x9DB2D2, rib * .7f + (x < 0 ? .3f : 0)), 0xF3E3C2, M.Clamp01(.95f - y / 50)); c = Col.Mix(Col.Times(c, t.Cast), t.Fog, t.Haze); m.Raw(d * R + Vector3.UnitY * (y - 22), -d, c, Vector2.Zero); }
            }
            for (int i = 0; i < N; i++) for (int k = 0; k < rows.Length - 1; k++) { int v = b + i * rows.Length + k; m.T.AddRange(new[] { v, v + 1, v + rows.Length + 1, v, v + rows.Length + 1, v + rows.Length }); }
        }
    }
}
