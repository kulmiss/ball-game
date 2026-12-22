using System;
using System.Numerics;

namespace BallGame.Core
{
    public enum BallGroup { Starter, Common, Rare, Legendary, Achievement, Lantern }

    public sealed class BallDef
    {
        public string Id = "", Name = "", How = ""; public BallGroup Group; public int Price;
        /// <summary>Colour for a direction on the unit ball.</summary>
        public Func<Vector3, int> Paint = _ => 0xFFFFFF;
        /// <summary>Extra pieces that stick out, such as ears. May be null.</summary>
        public Action<MeshData> Extra;
        public float Shine = .25f, Glow = 0;
    }

    /// <summary>The 36 balls. They only change the look.</summary>
    public static class Balls
    {
        const int Cream = 0xFFF6E0, Ink = 0x24120C, Red = 0xD8303A, Gold = 0xFFC421, Teal = 0x0F8F86, Navy = 0x27306B, W = 0xFFFFFF;
        static float Lat(Vector3 d) => (float)Math.Asin(M.Clamp(d.Y, -1, 1)) / M.Deg;
        static float Lon(Vector3 d) => (float)Math.Atan2(d.X, d.Z) / M.Deg + 180;
        static float Noise(Vector3 p) { float s = 0, a = 1; for (int i = 0; i < 4; i++) { s += a * (M.Sin(p.X * 1.7f + 1.3f * i + M.Sin(p.Y * 1.9f)) * M.Cos(p.Y * 1.5f - .7f * i + M.Sin(p.Z * 2.1f)) + M.Sin(p.Z * 1.6f + p.X)) * .5f; p = new Vector3(p.Y, p.Z, p.X) * 2.03f; a *= .5f; } return s * .5f; }
        static bool Near(Vector3 d, Vector3 c, float deg) => Vector3.Dot(d, Vector3.Normalize(c)) > M.Cos(deg * M.Deg);
        static readonly Vector3[] Spots = MakeSpots(60);
        static Vector3[] MakeSpots(int n) { var a = new Vector3[n]; for (int i = 0; i < n; i++) { float y = 1 - 2 * (i + .5f) / n, r = M.Sqrt(1 - y * y), t = i * 2.39996f; a[i] = new Vector3(r * M.Cos(t), y, r * M.Sin(t)); } return a; }
        static void Closest(Vector3 d, int n, out float a, out float b, out int id) { a = b = -2; id = 0; var s = n == 60 ? Spots : Cells(n); for (int i = 0; i < s.Length; i++) { float k = Vector3.Dot(d, s[i]); if (k > a) { b = a; a = k; id = i; } else if (k > b) b = k; } }
        static readonly System.Collections.Generic.Dictionary<int, Vector3[]> _cells = new System.Collections.Generic.Dictionary<int, Vector3[]>();
        static Vector3[] Cells(int n) { lock (_cells) { if (!_cells.TryGetValue(n, out var v)) _cells[n] = v = n == 32 ? Soccer() : MakeSpots(n); return v; } }
        static Vector3[] Soccer()
        {
            // 12 pentagon centres first, then 20 hexagon centres.
            float g = 1.618034f; var l = new System.Collections.Generic.List<Vector3>(); for (int i = 0; i < 4; i++) { float a = (i & 1) * 2 - 1, b = (i & 2) - 1; l.Add(new Vector3(0, a, b * g)); l.Add(new Vector3(a, b * g, 0)); l.Add(new Vector3(b * g, 0, a)); }
            for (int i = 0; i < 8; i++) l.Add(new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)); for (int i = 0; i < 4; i++) { float a = (i & 1) * 2 - 1, b = (i & 2) - 1; l.Add(new Vector3(0, a * g, b / g)); l.Add(new Vector3(a * g, b / g, 0)); l.Add(new Vector3(b / g, 0, a * g)); }
            for (int i = 0; i < l.Count; i++) l[i] = Vector3.Normalize(l[i]); return l.ToArray();
        }
        /// <summary>A happy face on the +Z side. Returns -1 where there is none.</summary>
        static int Face(Vector3 d, float eyeY = .22f, int white = W)
        {
            if (d.Z < 0) return -1; float x = M.Abs(d.X), y = d.Y;
            float ex = (x - .32f) / .14f, ey = (y - eyeY) / .18f, e = ex * ex + ey * ey; if (e < 1) { float px = (x - .31f) / .085f, py = (y - eyeY + .02f) / .12f, p = px * px + py * py; float gx = (d.X - (d.X > 0 ? .34f : -.29f)) / .03f, gy = (y - eyeY - .05f) / .04f; return gx * gx + gy * gy < 1 ? W : p < 1 ? Ink : white; }
            float my = y + .26f - x * x * .9f; if (x < .24f && M.Abs(my) < .028f) return Ink; return -1;
        }
        static void Ears(MeshData m, float x, float y, float r, int c, int inner) { for (int s = -1; s <= 1; s += 2) { m.Push().Move(s * x, y, -.02f).Size(1, 1, .55f).Ball(r, c, 10).Pop(); m.Push().Move(s * x, y, r * .32f).Size(1, 1, .4f).Ball(r * .6f, inner, 8).Pop(); } }
        static BallDef B(string id, string name, BallGroup g, int price, Func<Vector3, int> p, Action<MeshData> x = null, string how = "", float shine = .25f, float glow = 0) => new BallDef { Id = id, Name = name, Group = g, Price = price, Paint = p, Extra = x, How = how, Shine = shine, Glow = glow };

        static int Kitenge(Vector3 d)
        {
            float la = Lat(d), lo = Lon(d), a = M.Abs(la); float Tri(float n) => M.Abs(M.Frac(lo / 360 * n) - .5f) * 2;
            if (a < 22) { float k = Tri(10) + a / 22f; return k < .55f ? Cream : k < .8f ? 0xF0458A : k < 1f ? Gold : Navy; }
            if (a < 27) return Cream; if (a < 50) return Tri(14) * 23 > (a - 27) ? Teal : Gold; if (a < 54) return Cream; if (a < 74) return Tri(10) * 20 > (74 - a) ? Red : 0xF07A2B; return Teal;
        }
        static int Lion(Vector3 d, int mane, int skin) { int f = Face(d, .2f); if (f >= 0) return f; float r = (float)Math.Acos(M.Clamp(d.Z, -1, 1)) / M.Deg; if (Near(d, new Vector3(0, -.08f, 1), 8)) return 0x7A3218; if (r < 34 && d.Y < .02f) return Cream; if (r < 50) return skin; float an = (float)Math.Atan2(d.Y, d.X) / M.Deg + 180; return r < 58 + 14 * M.Abs(M.Frac(an / 24) - .5f) * 2 ? Col.Dark(mane, .12f) : (M.Frac(an / 24) < .5f ? mane : Col.Light(mane, .1f)); }

        public static readonly BallDef[] All =
        {
            B("classic", "Classic", BallGroup.Starter, 0, d => { float a = Lat(d); return M.Abs(a) < 11 ? Gold : M.Abs(a) < 17 ? Cream : Red; }),
            // Common
            B("football", "Football", BallGroup.Common, 300, d => { Closest(d, 32, out var a, out var b, out var i); return i < 12 ? 0x22242C : a - b < .012f ? 0x9AA0AE : W; }),
            B("basketball", "Basketball", BallGroup.Common, 300, d => M.Abs(d.Y) < .025f || M.Abs(d.X) < .025f || M.Abs(M.Abs(d.Z) - .55f - d.X * d.X * .3f) < .025f ? Ink : 0xEE7A26, null, "", .1f),
            B("beach", "Beach", BallGroup.Common, 300, d => { int k = (int)(Lon(d) / 60) % 6; return M.Abs(d.Y) > .96f ? W : new[] { Red, W, 0x1766C2, W, Gold, W }[k]; }, null, "", .4f),
            B("tennis", "Tennis", BallGroup.Common, 350, d => M.Abs(d.Y - .45f * M.Cos(2 * Lon(d) * M.Deg)) < .05f ? W : 0xD2E63C, null, "", .05f),
            B("wood", "Wood", BallGroup.Common, 350, d => { float k = M.Frac((d.X * 1.2f + Noise(d * 1.5f) * .25f) * 6); return Col.Mix(0xC98B4A, 0x9A602C, k); }, null, "", .15f),
            B("orange", "Orange", BallGroup.Common, 350, d => d.Y > .97f ? 0x3E8C3A : Col.Mix(0xFF9A2E, 0xF07F14, M.Frac(M.Sin(d.X * 91 + d.Y * 47 + d.Z * 73) * 99) * .6f), m => { m.Push().Move(0, .98f, 0).Cyl(.06f, .05f, .16f, 0x6B3F1E, 6).Pop(); m.Push().Move(.2f, 1.05f, 0).Turn(0, 0, -20).Size(1, .15f, .5f).Ball(.22f, 0x3FA34D, 8).Pop(); }),
            B("melon", "Watermelon", BallGroup.Common, 400, d => { float k = M.Abs(M.Frac(Lon(d) / 36 + Noise(d * 3) * .22f) - .5f); return k < .17f ? 0x14522C : 0x3FA845; }, null, "", .35f),
            B("coconut", "Coconut", BallGroup.Common, 400, d => { if (d.Y > .5f && (Near(d, new Vector3(.25f, 1, .1f), 7) || Near(d, new Vector3(-.2f, 1, .2f), 7) || Near(d, new Vector3(0, 1, -.28f), 7))) return 0x2E170A; return Col.Mix(0x8A5329, 0x5E3416, M.Frac(Lon(d) / 7 + Noise(d * 4))); }, null, "", .05f),
            B("marble", "Marble", BallGroup.Common, 450, d => { float n = M.Abs(M.Sin(d.X * 4 + Noise(d * 2.2f) * 6)); return n < .18f ? 0x8AD8D0 : Col.Mix(0x1A9A98, 0x0B5F6C, n); }, null, "", .7f),
            B("brick", "Brick", BallGroup.Common, 450, d => { float v = (Lat(d) + 90) / 15, u = Lon(d) / 36 + ((int)v & 1) * .5f; return M.Frac(v) < .13f || M.Frac(u) < .06f ? 0xE8D8C4 : ((int)u + (int)v) % 3 == 0 ? 0xB5452F : 0xC9553A; }, null, "", .05f),
            B("tyre", "Tyre", BallGroup.Common, 450, d => { float a = M.Abs(d.X); if (a > .82f) return a > .93f ? 0xB9BCC8 : 0x3A3740; float an = (float)Math.Atan2(d.Y, d.Z) / M.Deg; return M.Frac(an / 15 + (d.X > 0 ? a * 1.2f : -a * 1.2f + .5f)) < .28f || a < .05f ? 0x17151B : 0x34313A; }, null, "", .15f),
            B("candy", "Sweet", BallGroup.Common, 500, d => M.Frac(Lon(d) / 60 + d.Y * .9f) < .5f ? 0xFF6FA5 : W, null, "", .5f),
            B("button", "Button", BallGroup.Common, 500, d => { float r = M.Sqrt(d.X * d.X + d.Y * d.Y); if (M.Abs(M.Abs(d.X) - .17f) < .08f && M.Abs(M.Abs(d.Y) - .17f) < .08f) return 0x0B3E74; return r > .55f && r < .64f ? 0x0F55A0 : 0x2F8AF0; }, null, "", .4f),
            B("target", "Target", BallGroup.Common, 600, d => ((int)((float)Math.Acos(M.Clamp(M.Abs(d.Z), 0, 1)) / M.Deg / 15) & 1) == 0 ? Red : W),
            // Rare
            B("kitenge", "Kitenge", BallGroup.Rare, 1200, Kitenge),
            B("zebra", "Zebra", BallGroup.Rare, 1200, d => { int f = Face(d); if (f >= 0) return f; return M.Sin(d.Y * 15 + Noise(d * 1.8f) * 5) > .1f ? 0x24202A : W; }, m => Ears(m, .5f, .92f, .22f, W, 0x3A3540)),
            B("giraffe", "Giraffe", BallGroup.Rare, 1200, d => { int f = Face(d); if (f >= 0) return f; Closest(d, 40, out var a, out var b, out _); return a - b < .035f ? 0xFFE3A0 : 0xB4662C; }, m => { for (int s = -1; s <= 1; s += 2) m.Push().Move(s * .3f, .9f, 0).Cyl(.07f, .06f, .32f, 0xFFD27A, 7).Move(0, .36f, 0).Ball(.12f, 0x7A3E18, 8).Pop(); }),
            B("leopard", "Leopard", BallGroup.Rare, 1200, d => { int f = Face(d); if (f >= 0) return f; Closest(d, 60, out var a, out _, out var i); float r = (float)Math.Acos(M.Clamp(a, -1, 1)) / M.Deg; return r < 5 ? 0xC97A2A : r < 9.5f && M.Frac(Lon(d) / 45 + i * .3f) > .22f ? 0x3A2010 : 0xF2B04A; }, m => Ears(m, .62f, .78f, .24f, 0xF2B04A, 0x7A3E18)),
            B("beads", "Beads", BallGroup.Rare, 1200, d => { float v = (Lat(d) + 90) / 12; int r = (int)v; float u = Lon(d) / 360 * Math.Max(6, (int)(30 * M.Cos((r * 12 - 84) * M.Deg))); float x = M.Frac(u) - .5f, y = M.Frac(v) - .5f; int c = new[] { Red, Gold, 0x1766C2, W, 0x1F9A50, 0xF07A2B }[(r + (int)(u / 3)) % 6]; return x * x + y * y > .2f ? Ink : x * x + (y - .15f) * (y - .15f) < .02f ? Col.Light(c, .5f) : c; }, null, "", .3f),
            B("drum", "Drum", BallGroup.Rare, 1200, d => { float a = M.Abs(d.Y); if (a > .74f) return a > .78f ? 0xF5E2BE : 0x5A2C12; float u = Lon(d) / 30, k = M.Abs(M.Frac(u) - .5f) * 2, y = d.Y / .74f * .5f + .5f; return M.Abs(k - y) < .09f ? Cream : ((int)u & 1) == 0 ? 0xC8402C : 0xB03522; }),
            B("monkey", "Monkey", BallGroup.Rare, 1200, d => { int f = Face(d, .2f); if (f >= 0) return f; float x = M.Abs(d.X); return d.Z > 0 && (Near(new Vector3(x, d.Y, d.Z), new Vector3(.3f, .2f, .9f), 22) || Near(d, new Vector3(0, -.28f, 1), 28)) ? 0xF7CFA0 : 0x8A4E2A; }, m => Ears(m, 1.0f, .1f, .3f, 0x8A4E2A, 0xF7CFA0)),
            B("mango", "Happy Mango", BallGroup.Rare, 1200, d => { int f = Face(d); if (f >= 0) return f; if (d.Z > 0 && Near(new Vector3(M.Abs(d.X), d.Y, d.Z), new Vector3(.55f, -.08f, .8f), 8)) return 0xFF6A4A; return Col.Mix(0xFFC02E, d.X > 0 ? 0xF0683A : 0x9CC23C, M.Smooth(M.Abs(d.X) * 1.1f - .25f)); }, m => { m.Push().Move(0, .97f, 0).Cyl(.07f, .06f, .2f, 0x6B3F1E, 6).Pop(); m.Push().Move(.26f, 1.1f, 0).Turn(0, 0, 18).Size(1, .15f, .5f).Ball(.28f, 0x3FA34D, 8).Pop(); }),
            // Legendary
            B("gold", "Pure Gold", BallGroup.Legendary, 3000, d => Col.Mix(0xFFD75A, 0xC98508, M.Clamp01(.5f - d.Y * .5f + Noise(d * 1.2f) * .15f)), null, "", 1f),
            B("lava", "Lava", BallGroup.Legendary, 3000, d => { float n = M.Abs(Noise(d * 2.6f)); return n < .07f ? 0xFFE45A : n < .15f ? 0xFF7A1A : Col.Mix(0x4A1C14, 0x24100E, n); }, null, "", .2f, .5f),
            B("galaxy", "Galaxy", BallGroup.Legendary, 3000, d => { float n = Noise(d * 1.7f); if (M.Frac(M.Sin(M.Clamp((int)(d.X * 40), -40, 40) * 12.9f + (int)(d.Y * 40) * 78.2f + (int)(d.Z * 40) * 37.7f) * 437.5f) > .985f) return W; return n > .15f ? Col.Mix(0x5A2BB0, 0xF05AC0, M.Clamp01((n - .15f) * 2.2f)) : Col.Mix(0x1A1450, 0x2A62C8, M.Clamp01(-n * 1.6f)); }, null, "", .5f, .35f),
            B("disco", "Disco", BallGroup.Legendary, 3000, d => { float v = (Lat(d) + 90) / 12; int r = (int)v, n = Math.Max(4, (int)(30 * M.Cos((r * 12 - 84) * M.Deg))); float u = Lon(d) / 360 * n; if (M.Frac(v) < .1f || M.Frac(u) < .1f) return 0x3A3C58; int h = (r * 7 + (int)u * 13) % 7; return new[] { 0xE8ECFA, 0xFF7AC0, 0x7AE0F0, 0xFFE07A, 0xC0C8E0, 0xB08AFF, 0xFFFFFF }[h]; }, null, "", 1f, .2f),
            // Achievements
            B("lion", "Lion", BallGroup.Achievement, 0, d => Lion(d, 0xD9702A, 0xFFB84A), m => Ears(m, .6f, .84f, .26f, 0xE88A32, 0xFFD9A0), "Earn 35 stars"),
            B("elephant", "Elephant", BallGroup.Achievement, 0, d => { int f = Face(d, .3f); if (f >= 0 && d.Y > 0) return f; return d.Y < -.55f ? 0x8FB4DC : 0xA9C8EA; }, m => { for (int s = -1; s <= 1; s += 2) { m.Push().Move(s * 1.02f, .15f, -.1f).Turn(0, s * 20, 0).Size(1, 1.1f, .25f).Ball(.5f, 0x8FB4DC, 11).Pop(); m.Push().Move(s * 1.02f, .15f, 0).Turn(0, s * 20, 0).Size(1, 1.1f, .2f).Ball(.34f, 0xF7B8C8, 9).Pop(); } for (int i = 0; i < 5; i++) m.Push().Move(0, -.02f - i * .14f, 1.0f + M.Sin(i * .9f) * .16f).Ball(.19f - i * .015f, 0x9DBEE4, 8).Pop(); }, "Earn 100 stars"),
            B("rainbow", "Rainbow", BallGroup.Achievement, 0, d => { float k = (Lat(d) + 90) / 180 * 6.99f; return new[] { 0x8A4FE0, 0x3F6FF0, 0x2FB5E8, 0x3FBF5A, 0xFFD23A, 0xFF8A2A, 0xEE3E4A }[(int)M.Clamp(k, 0, 6)]; }, null, "Earn 200 stars", .5f),
            B("goldlion", "Golden Lion", BallGroup.Achievement, 0, d => Lion(d, 0xE0A010, 0xFFDF7A), m => Ears(m, .6f, .84f, .26f, 0xF0B820, 0xFFF0B0), "Collect 7 daily rewards", .8f),
            // Lantern pieces, one for each world
            B("sunset", "Goldgrass Glow", BallGroup.Lantern, 0, d => { float y = d.Y + .02f * M.Sin(Lon(d) * M.Deg * 5); if (y < -.12f) return Col.Mix(0x5A1E2E, 0x2A0C14, -y); if (Near(d, new Vector3(0, .12f, 1), 20)) return 0xFFF0A8; if (y < .02f + .1f * M.Abs(M.Sin(Lon(d) * M.Deg * 3))) return 0x7A2A2E; return Col.Mix(0xFFC24A, 0xC03A6A, M.Clamp01(y * 1.2f)); }, null, "Find the lantern piece in Goldgrass Plains", .3f, .3f),
            B("wave", "Coral Tide", BallGroup.Lantern, 0, d => { float k = d.Y * 5 + M.Sin(Lon(d) * M.Deg * 6) * .35f, f = M.Frac(k); return f < .14f ? W : (int)Math.Floor(k) % 2 == 0 ? 0x18A8C0 : 0xFF7F66; }, null, "Find the lantern piece in Coral Bay", .5f, .15f),
            B("cloth", "Market Cloth", BallGroup.Lantern, 0, d => { int s = (int)(Lon(d) / 45) & 3, r = (int)((Lat(d) + 90) / 30); int a = new[] { 0xF2667F, 0x1F9A50, Gold, 0x7A3CC8 }[(s + r) & 3]; float u = M.Frac(Lon(d) / 45) - .5f, v = M.Frac((Lat(d) + 90) / 30) - .5f, q = u * u + v * v; return M.Abs(u) > .46f || M.Abs(v) > .46f ? Cream : q < .02f ? Cream : q < .07f ? a : q < .11f ? Cream : a; }, null, "Find the lantern piece in Drumbeat Market", .2f, .15f),
            B("neon", "City Neon", BallGroup.Lantern, 0, d => { Closest(d, 40, out var a, out var b, out var i); return a - b < .02f ? (i % 2 == 0 ? 0x25F0E8 : 0xFF4FB0) : a - b < .05f ? 0x5A2AA8 : 0x1C1048; }, null, "Find the lantern piece in Lantern City", .4f, .6f),
            B("ice", "Frost Light", BallGroup.Lantern, 0, d => { Closest(d, 40, out var a, out var b, out var i); return a - b < .015f ? W : Col.Mix(0x9FDCF8, 0x5FA8E8, M.Frac(i * .37f)); }, null, "Find the lantern piece in Frostpeak", .9f, .2f),
        };
        public static int IndexOf(string id) { for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return i; return -1; }

        /// <summary>A texture wrapped around the ball, as RGB bytes with the first row at the bottom.</summary>
        public static byte[] Texture(int ball, int w, int h)
        {
            var p = All[ball].Paint; var o = new byte[w * h * 3];
            for (int y = 0; y < h; y++) { float la = ((y + .5f) / h - .5f) * M.PI, cy = M.Cos(la), sy = M.Sin(la); for (int x = 0; x < w; x++) { float lo = (x + .5f) / w * 2 * M.PI - M.PI; int c = p(new Vector3(cy * M.Sin(lo), sy, cy * M.Cos(lo))); int i = (y * w + x) * 3; o[i] = (byte)(c >> 16); o[i + 1] = (byte)(c >> 8); o[i + 2] = (byte)c; } }
            return o;
        }
    }
}
