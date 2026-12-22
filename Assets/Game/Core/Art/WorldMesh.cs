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
        readonly LevelData lv; readonly Theme th; Rng r;
        float[] _gy, _gx; float _z0; int _nz;

        public WorldMesh(LevelData level) { lv = level; th = Theme.All[level.World]; r = new Rng((uint)level.Number * 31u + 7u); BuildTrack(); BuildGround(); BuildProps(); }

        // ---------- track ----------
        void BuildTrack()
        {
            foreach (var b in lv.Ribbons) for (int i = 0; i < b.Pts.Count - 1; i += 40) Track.Add(RibbonMesh(b, i, Math.Min(b.Pts.Count - 1, i + 40)));
            var pads = new MeshData(); int[] c = { 0x1766C2, 0x1F9A50, 0xFFC421, 0xF07A2B, 0xD8303A };
            foreach (var p in lv.Pads)
            {
                int k = c[p.Mult - 1]; pads.Push().Move(p.F.P.X, p.F.P.Y - .3f, p.F.P.Z); var piece = new MeshData(); piece.Box(10, .6f, p.HalfLen * 2 - .08f, Col.Dark(k, .3f), .05f, k);
                PadText(piece, p.Mult); pads.Add(piece, Vector3.Zero, p.F.Rot, 1); pads.Pop();
            }
            Track.Add(pads);
            var arch = new MeshData(); var f = lv.At(lv.FinishS); arch.Add(Props.FinishArch(), f.P, f.Rot, 1);
            for (int i = 0; i < 12; i++) for (int j = 0; j < 2; j++) { float w = f.W * 2 / 12; arch.Add(new MeshData().Box(w, .02f, .5f, ((i + j) & 1) == 0 ? 0xFFFFFF : 0x24120C, 0), f.At(-f.W + (i + .5f) * w, .015f, j * .5f - .25f), f.Rot, 1); }
            Track.Add(arch);
        }
        static readonly string[] Digits = { "010110010010111", "111001111100111", "111001111001111", "101101111001001", "111100111001111" };
        static void PadText(MeshData m, int n)
        {
            // "x" and a digit made of raised blocks.
            const float s = .55f; string d = Digits[n - 1];
            for (int i = 0; i < 15; i++) if (d[i] == '1') m.Push().Move(.7f + (i % 3) * s, .31f, (2 - i / 3) * s).Box(s, .05f, s, 0xFFFFFF, 0).Pop();
            for (int i = 0; i < 5; i++) { m.Push().Move(-1.7f + i * .38f, .31f, -.75f + i * .38f).Box(.5f, .05f, .5f, 0xFFFFFF, 0).Pop(); m.Push().Move(-1.7f + i * .38f, .31f, .77f - i * .38f).Box(.5f, .05f, .5f, 0xFFFFFF, 0).Pop(); }
        }

        MeshData RibbonMesh(Ribbon b, int from, int to)
        {
            var m = new MeshData(); const float bw = .5f, depth = .7f;
            int c0 = b.Style == 1 || b.Style == 2 ? th.Ramp : b.Style == 3 ? th.TriA : th.Track, c1 = b.Style == 1 || b.Style == 2 ? Col.Light(th.Ramp, .22f) : b.Style == 3 ? Col.Light(th.TriA, .25f) : th.Track2;
            for (int i = from; i < to; i++)
            {
                Frame a = b.Pts[i], z = b.Pts[i + 1]; float e = Math.Min(bw, a.W * .3f); int top = (((int)b.S[i] / 4) & 1) == 0 ? c0 : c1;
                if (b.Style == 1 || b.Style == 2) top = ((int)b.S[i] & 1) == 0 ? c0 : c1;
                m.Quad(a.At(-a.W + e, 0), z.At(-z.W + e, 0), z.At(z.W - e, 0), a.At(a.W - e, 0), top);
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
                        Q(A(a.W, 0), Z(z.W, 0), Z(z.W + .04f, rl1), A(a.W + .04f, rl0), cd); Q(A(a.W + .04f, rl0), Z(z.W + .04f, rl1), Z(z.W + th0, rl1), A(a.W + th0, rl0), cc);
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
        float Depth => lv.World == 3 ? 15f : lv.World == 1 ? 6.5f : 5.5f;
        /// <summary>Ground height and track centre for a Z position. The track always moves towards +Z, so this is well defined.</summary>
        void Along(float z, out float y, out float x)
        {
            float k = M.Clamp((z - _z0) / 4f, 0, _nz - 1.01f); int i = (int)k; y = M.Lerp(_gy[i], _gy[i + 1], k - i); x = M.Lerp(_gx[i], _gx[i + 1], k - i);
        }
        float Height(float dx, float z, float baseY)
        {
            float a = M.Abs(dx), n = M.Sin(dx * .13f + z * .05f) + M.Sin(z * .11f - dx * .07f);
            float far = M.Smooth((a - 22) / 50f);
            switch (lv.World)
            {
                case 1: case 3: return baseY;
                case 4: return baseY + n * .8f + far * 14f;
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

        // ---------- scenery ----------
        void BuildProps()
        {
            var cache = new Dictionary<string, MeshData>(); MeshData Get(string k, Func<MeshData> f) { if (!cache.TryGetValue(k, out var v)) cache[k] = v = f(); return v; }
            float zEnd = lv.Guide[lv.Guide.Count - 1].P.Z + 90; int side = 1, step = 0; var used = new List<Vector3>();
            void Place(MeshData m, float rad, float dx, float z, float sc, bool faceTrack = false, float sink = .15f)
            {
                Along(z, out var y, out var x); float px = x + dx;
                for (int i = Math.Max(0, used.Count - 14); i < used.Count; i++) { var u = used[i]; float ddx = u.X - px, ddz = u.Z - z; if (ddx * ddx + ddz * ddz < (u.Y + rad) * (u.Y + rad) * .7f) return; }
                foreach (var g in lv.Guide) { if (M.Abs(g.P.Z - z) > rad + 14) continue; float ax = g.P.X - px, az = g.P.Z - z, need = rad + 8.2f; if (ax * ax + az * az < need * need) return; }
                float yaw = faceTrack ? (dx > 0 ? -110 : 110) * M.Deg + r.Range(-.4f, .4f) : r.Range(0, 6.28f); used.Add(new Vector3(px, rad, z));
                Chunk(z).Add(m, new Vector3(px, Height(dx, z, y) - sink, z), M.AxisAngle(Vector3.UnitY, yaw), sc);
            }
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

        /// <summary>The far background that travels with the camera, centred on the origin.</summary>
        public static MeshData Backdrop(int world)
        {
            var t = Theme.All[world]; var m = new MeshData();
            // Sky dome in soft bands.
            int n = 14; for (int i = 0; i < n; i++)
            {
                float a0 = M.Lerp(-12, 90, i / (float)n) * M.Deg, a1 = M.Lerp(-12, 90, (i + 1) / (float)n) * M.Deg; const float R = 400;
                int S(float a) { float k = M.Clamp01(a / (75 * M.Deg)); return k < .28f ? Col.Mix(t.SkyLow, t.SkyMid, k / .28f) : Col.Mix(t.SkyMid, t.SkyTop, (k - .28f) / .72f); }
                for (int s = 0; s < 24; s++)
                {
                    float b0 = s * M.PI / 12, b1 = (s + 1) * M.PI / 12; Vector3 P(float a, float b) => new Vector3(R * M.Cos(a) * M.Sin(b), R * M.Sin(a), R * M.Cos(a) * M.Cos(b));
                    int v = m.V.Count; Vector3 p0 = P(a0, b0), p1 = P(a1, b0), p2 = P(a1, b1), p3 = P(a0, b1);
                    foreach (var (p, a) in new[] { (p0, a0), (p1, a1), (p2, a1), (p3, a0) }) { m.V.Add(p); m.N.Add(-M.Norm(p)); m.C.Add(S(a)); }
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
    }
}
