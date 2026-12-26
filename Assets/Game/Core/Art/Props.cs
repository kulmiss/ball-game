using System;
using System.Numerics;

namespace BallGame.Core
{
    /// <summary>Every model in the game, made from simple shapes. All stand on y = 0 and face +Z unless noted.</summary>
    public static class Props
    {
        const int Ink = 0x3A1407, Cream = 0xFFF6E0, Gold = 0xFFC421, Red = 0xD8303A, Teal = 0x0F8F86, Navy = 0x27306B, Wood = 0xB9783C, White = 0xFFFFFF;
        static MeshData New() => new MeshData();
        static void Eye(MeshData m, float x, float y, float z, float r)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                m.Push().Move(s * x, y, z).Size(1, 1, .6f).Ball(r, White, 8).Pop();
                m.Push().Move(s * x * .97f, y, z + r * .45f).Size(1, 1, .5f).Ball(r * .55f, 0x24120C, 7).Pop();
            }
        }
        static void Leg(MeshData m, float x, float z, float h, float r, int c, int hoof) { m.Push().Move(x, 0, z).Cyl(r * 1.1f, r, h * .25f, hoof, 7).Move(0, h * .25f, 0).Cyl(r, r, h * .85f, c, 7).Pop(); }

        // ---------- obstacles ----------
        public static MeshData For(MeshId id, int v)
        {
            var m = New();
            switch (id)
            {
                case MeshId.Beam:
                {
                    // A painted log lying along X, with gold caps.
                    m.Push().Turn(0, 0, 90).Move(0, -.5f, 0); int[] k = { Red, Cream, Teal, Cream, Gold, Cream, Teal, Cream, Red }; var p = new Vector2[10]; for (int i = 0; i < 10; i++) p[i] = new Vector2(.5f, .035f + i * .93f / 9);
                    m.Skin(Surf.Planks).Lathe(p, 14, (i, s) => k[i]); m.Skin(Surf.Metal); foreach (float y in new[] { 0f, .955f }) m.Lathe(new[] { new Vector2(0, y - .006f), new Vector2(.42f, y - .004f), new Vector2(.6f, y + .006f), new Vector2(.6f, y + .039f), new Vector2(.42f, y + .049f), new Vector2(0, y + .051f) }, 14, (i, s) => 0xFFC93A); m.Pop(); break;
                }
                case MeshId.Post:
                {
                    var p = new Vector2[6]; for (int i = 0; i < 6; i++) p[i] = new Vector2(.5f, -.5f + i * .2f); m.Skin(Surf.Planks).Lathe(p, 14, (i, s) => (i & 1) == 0 ? Teal : 0x12A79A);
                    m.Skin(Surf.Metal); for (int i = 0; i < 4; i++) { float y = -.3f + i * .2f; m.Lathe(new[] { new Vector2(.5f, y - .014f), new Vector2(.6f, y - .008f), new Vector2(.6f, y + .008f), new Vector2(.5f, y + .014f) }, 14, (a, s) => 0xFFC93A); } break;
                }
                case MeshId.Rod: { var p = new Vector2[9]; for (int i = 0; i < 9; i++) p[i] = new Vector2(.5f, -.5f + i / 8f); m.Skin(Surf.Metal).Lathe(p, 10, (i, s) => (i & 1) == 0 ? 0xFFC93A : 0xE99A1A); break; }
                case MeshId.HammerHead:
                {
                    // A big painted drum with round shoulders, gold hoops and a target on each end.
                    int c = v % 3 == 0 ? Red : v % 3 == 1 ? 0xF07A2B : 0x7A3CC8, d = Col.Dark(c, .18f); m.Push().Turn(0, 0, 90).Move(0, -1.35f, 0); var p = new System.Collections.Generic.List<Vector2>();
                    for (int i = 0; i <= 4; i++) { float a = i * M.PI / 8; p.Add(new Vector2(.60f + .22f * M.Sin(a), .22f - .22f * M.Cos(a))); } for (int i = 1; i <= 5; i++) p.Add(new Vector2(.82f + .05f * M.Sin(i * M.PI / 6), .22f + i * 2.26f / 6)); for (int i = 4; i >= 0; i--) { float a = i * M.PI / 8; p.Add(new Vector2(.60f + .22f * M.Sin(a), 2.48f + .22f * M.Cos(a))); }
                    m.Skin(Surf.Paint).Lathe(p.ToArray(), 22, (i, s) => i < 4 || i > 9 ? d : i == 6 || i == 7 ? Cream : c);
                    m.Skin(Surf.Metal); foreach (float y in new[] { .32f, .97f, 1.73f, 2.38f }) m.Push().Move(0, y, 0).Ring(.86f, .06f, 0xFFC93A, 22, 6).Pop();
                    m.Skin(Surf.Paint); for (int e = 0; e < 2; e++) { m.Push(); if (e == 1) m.Move(0, 2.7f, 0).Turn(180, 0, 0); int[] k = { Gold, c, Cream }; for (int i = 0; i < 3; i++) { float a = .2f * i, b = .2f * (i + 1); m.Lathe(new[] { new Vector2(a, 0), new Vector2(b, 0) }, 22, (q, s) => k[i]); } m.Pop(); } m.Pop(); break;
                }
                case MeshId.SpinPost: m.Skin(Surf.Paint).Lathe(new[] { new Vector2(0, 0), new Vector2(.72f, 0), new Vector2(.7f, .12f), new Vector2(.5f, .22f), new Vector2(.4f, .34f), new Vector2(.4f, .8f) }, 18, (i, s) => i == 1 ? Red : Teal); m.Skin(Surf.Metal).Push().Move(0, .24f, 0).Ring(.5f, .06f, 0xFFC93A, 18, 6).Pop().Push().Move(0, .84f, 0).Ring(.38f, .07f, 0xFFC93A, 18, 6).Pop().Push().Move(0, .98f, 0).Ball(.33f, 0xFFC93A, 14).Pop(); break;
                case MeshId.SpinBar:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Push().Size(s, 1, 1).Turn(0, 0, -90); var p = new Vector2[17]; for (int i = 0; i < 17; i++) { float y = i / 16f; p[i] = new Vector2(.28f * (i == 16 ? 0 : i == 15 ? .72f : 1) * (1 + .05f * M.Sin(i * M.PI / 2)), y); }
                        m.Skin(Surf.Paint).Lathe(p, 14, (i, q) => ((i / 2) & 1) == 0 ? 0xF0357F : Cream); m.Pop();
                    }
                    break;
                case MeshId.Zebra: Zebra(m); break;
                case MeshId.Deck: m.Skin(Surf.Planks).Box(1, 1, 1, Wood, 0, 0xD9A05C); break;
                case MeshId.Platform: m.Box(1, 1, 1, 0x8A5A2C, 0, 0xE0B070); for (int i = 0; i < 5; i++) m.Push().Move(0, .52f, -.4f + i * .2f).Box(.98f, .06f, .03f, 0xA8743C, 0).Pop();
                    for (int s = -1; s <= 1; s += 2) m.Push().Move(s * .485f, .55f, 0).Box(.03f, .15f, 1, Gold, 0).Pop(); break;
                case MeshId.Boat: BoomTower(m); break;
                case MeshId.Boom: m.Push().Turn(0, 0, 90).Move(0, -.5f, 0); for (int i = 0; i < 6; i++) { m.Cyl(.3f, .3f, 1 / 6f, (i & 1) == 0 ? 0xF0593E : Cream, 9); m.Move(0, 1 / 6f, 0); } m.Pop(); break;
                case MeshId.Marker: m.Ring(.62f, .06f, 0xF0484E, 20, 4).Push().Turn(0, 45, 0).Box(.9f, .05f, .12f, 0xF0484E, 0).Pop().Push().Turn(0, -45, 0).Box(.9f, .05f, .12f, 0xF0484E, 0).Pop(); break;
                case MeshId.Coconut: m.Ball(.5f, 12, (i, s) => (i + s) % 3 == 0 ? 0x6B3F1E : 0x7C4B25); for (int i = 0; i < 3; i++) m.Push().Turn(0, i * 120, 0).Move(.15f, .42f, 0).Ball(.08f, 0x2E170A, 6).Pop(); break;
                case MeshId.PusherBase: m.Push().Move(0, .55f, 0).Box(1.1f, 2.4f, 2.6f, 0x7A3CC8, .12f, 0x9458E0).Pop(); m.Push().Move(-.6f, .55f, 0).Box(.14f, 1.2f, 1.2f, Ink, .03f).Pop(); break;
                case MeshId.PusherHead:
                    m.Box(1.9f, 1.4f, 2.2f, 0x1F9A50, .15f); m.Push().Move(-.98f, 0, 0).Box(.28f, 1.44f, 2.24f, Gold, .12f).Pop();
                    for (int i = -1; i <= 1; i++) m.Push().Move(.2f, .72f, i * .66f).Box(1.2f, .05f, .3f, Cream, 0).Pop(); break;
                case MeshId.Cart: Cart(m); break;
                case MeshId.Drum: Drum(m); break;
                case MeshId.Tile: { int t = (v & 1) == 0 ? 0xFFC421 : 0x25D0C8; if (v >= 2) t = Col.Mix(t, 0xF0484E, .65f); m.Box(1, 1, 1, Col.Dark(t, .35f), 0, t); break; }
                case MeshId.Matatu: Matatu(m, new[] { 0x1766C2, 0xD8303A, 0xFFC421, 0x1F9A50 }[v & 3], new[] { 0xFFC421, 0xFFF6E0, 0xD8303A, 0xF0458A }[v & 3]); break;
                case MeshId.BossMatatu: m.Size(1.65f); Matatu(m, Gold, Red); break;
                case MeshId.Boda: Boda(m, v == 0 ? Red : 0x1766C2); break;
                case MeshId.Bridge: Bridge(m); break;
                case MeshId.Chain: for (int i = 0; i < 10; i++) m.Push().Move(0, -.45f + i * .1f, 0).Turn(0, (i & 1) * 90, 0).Box(.22f, .085f, .1f, (i & 1) == 0 ? 0x55608F : 0x6E7AAE, 0).Pop(); break;
                case MeshId.Snowball: case MeshId.BossSnowball: Snow(m); break;
                case MeshId.LobeliaCore: m.Cyl(.75f, .55f, .3f, 0x4E7A3A, 12).Push().Move(0, .3f, 0).Lathe(new[] { new Vector2(.38f, 0), new Vector2(.46f, .5f), new Vector2(.36f, 1.2f), new Vector2(0, 1.9f) }, 10, (i, s) => (s & 1) == 0 ? 0x8C6BD8 : 0xB79AF0).Pop(); break;
                case MeshId.Leaf:
                {
                    int a = 0x5FB34C, b = 0x3E8C3A; Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
                    m.Quad(P(-.12f, 0, 0), P(-.38f, .12f, .55f), P(0, .02f, .55f), P(0, -.05f, 0), a); m.Quad(P(0, -.05f, 0), P(0, .02f, .55f), P(.38f, .12f, .55f), P(.12f, 0, 0), b);
                    m.Face(P(-.38f, .12f, .55f), P(0, .06f, 1), P(0, .02f, .55f), a); m.Face(P(0, .02f, .55f), P(0, .06f, 1), P(.38f, .12f, .55f), b);
                    m.Quad(P(0, -.09f, 0), P(0, -.03f, .55f), P(-.38f, .08f, .55f), P(-.12f, -.04f, 0), b); m.Quad(P(.12f, -.04f, 0), P(.38f, .08f, .55f), P(0, -.03f, .55f), P(0, -.09f, 0), b);
                    m.Face(P(0, -.03f, .55f), P(0, .06f, 1), P(-.38f, .08f, .55f), b); m.Face(P(.38f, .08f, .55f), P(0, .06f, 1), P(0, -.03f, .55f), b); break;
                }
                case MeshId.Rhino: Rhino(m); break;
                case MeshId.Balloon: Balloon(m, v); break;
                case MeshId.Spring:
                    // A drum skin on a low frame. Two arrows show the way.
                    m.Skin(Surf.Planks).Push().Move(0, .02f, 0).Box(2, .1f, 2.3f, 0x8A4A22, 0).Pop(); m.Skin(Surf.Cloth).Push().Move(0, .11f, 0).Box(1.9f, .09f, 2.05f, 0xFFF0D0, 0).Pop(); m.Skin(Surf.Paint); for (int i = 0; i < 12; i++) m.Push().Move(-.92f + i * .167f, .165f, i % 2 == 0 ? 1.0f : -1.0f).Box(.09f, .02f, .24f, i % 4 < 2 ? Red : Teal, 0).Pop();
                    m.Skin(Surf.Paint, MeshData.Glow); for (int i = 0; i < 2; i++) { float z = i * .62f - .5f; m.Quad(new Vector3(-.5f, .17f, z - .1f), new Vector3(0, .17f, z + .5f), new Vector3(0, .17f, z + .16f), new Vector3(-.5f, .17f, z - .44f), 0xFF7A2E); m.Quad(new Vector3(0, .17f, z + .5f), new Vector3(.5f, .17f, z - .1f), new Vector3(.5f, .17f, z - .44f), new Vector3(0, .17f, z + .16f), 0xFF7A2E); } m.Skin(Surf.Paint); break;
                case MeshId.Dash: { int c = v == 1 ? 0xFFF3A0 : 0x28C8F0; m.Skin(Surf.Paint, MeshData.Glow); m.Quad(new Vector3(-1, 0, -.35f), new Vector3(0, 0, .55f), new Vector3(0, 0, .05f), new Vector3(-1, 0, -.85f), c); m.Quad(new Vector3(0, 0, .55f), new Vector3(1, 0, -.35f), new Vector3(1, 0, -.85f), new Vector3(0, 0, .05f), c); m.Skin(Surf.Paint); break; }
                case MeshId.Vent: m.Skin(Surf.Rock).Lathe(new[] { new Vector2(.98f, 0), new Vector2(.86f, .1f), new Vector2(.66f, .12f), new Vector2(.6f, .03f), new Vector2(0, .03f) }, 14, (i, s) => i < 2 ? (s % 2 == 0 ? 0x9AA0A8 : 0x868D98) : i == 2 ? 0x5A6A78 : 0x3FC8E0); m.Skin(Surf.Paint); break;
                case MeshId.Water:
                    m.Skin(Surf.Metal).Lathe(new[] { new Vector2(.5f, 0), new Vector2(.62f, .9f), new Vector2(.5f, 2f), new Vector2(.66f, 2.9f), new Vector2(.4f, 3.5f), new Vector2(0, 3.7f) }, 12, (i, s) => (s + i) % 3 == 0 ? 0xFFFFFF : s % 2 == 0 ? 0x8FE4F6 : 0x5CC8EC); m.Skin(Surf.Paint);
                    for (int i = 0; i < 9; i++) m.Push().Turn(0, i * 40, 0).Move(.75f + i % 3 * .16f, 2.3f + i % 4 * .42f, 0).Ball(.17f - i % 3 * .03f, i % 2 == 0 ? White : 0xA8ECFA, 6).Pop(); for (int i = 0; i < 8; i++) m.Push().Turn(0, i * 45, 0).Move(.62f, .1f, 0).Ball(.2f, White, 6).Pop(); break;
                case MeshId.Log:
                    // One metre long: the game stretches it.
                    m.Skin(Surf.Planks).Push().Move(-.5f, 0, 0).Turn(0, 0, -90).Lathe(new[] { new Vector2(.55f, 0), new Vector2(.57f, .5f), new Vector2(.55f, 1) }, 14, (i, s) => s % 3 == 0 ? 0x7A4826 : 0x94592F).Pop(); for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 3; i++) { float q = .55f - i * .17f, x = e * (.5f + i * .002f); int c = i % 2 == 0 ? 0xF0CF96 : 0xCF9A5A; for (int s = 0; s < 14; s++) { float a = s * M.PI / 7, b = a + M.PI / 7; var p = new Vector3(x, M.Cos(a) * q, M.Sin(a) * q); var w = new Vector3(x, M.Cos(b) * q, M.Sin(b) * q); if (e > 0) m.Face(new Vector3(x, 0, 0), p, w, c); else m.Face(new Vector3(x, 0, 0), w, p, c); } }
                    m.Skin(Surf.Paint); for (int e = -1; e <= 1; e += 2) m.Push().Move(e * .36f, 0, 0).Turn(0, 0, 90).Move(0, -.03f, 0).Lathe(new[] { new Vector2(.555f, 0), new Vector2(.6f, .015f), new Vector2(.6f, .045f), new Vector2(.555f, .06f) }, 14, (i, s) => Red).Pop(); break;
                case MeshId.Gate:
                {
                    // A tall painted shield, one by one: the game stretches it.
                    int a = v == 0 ? Red : 0x1766C2; m.Skin(Surf.Planks).Box(1, 1, .3f, 0x7A3F1E, .02f); for (int f = -1; f <= 1; f += 2) { m.Push().Turn(0, f < 0 ? 180 : 0, 0); void El(float w, float h, float z, int c) { for (int i = 0; i < 24; i++) { float q = i * M.PI / 12, u = q + M.PI / 12; m.Face(new Vector3(0, 0, z), new Vector3(M.Cos(q) * w, M.Sin(q) * h, z), new Vector3(M.Cos(u) * w, M.Sin(u) * h, z), c); } }
                        m.Skin(Surf.Cloth); El(.46f, .47f, .155f, Cream); El(.42f, .43f, .16f, a); El(.27f, .40f, .165f, Cream); El(.22f, .36f, .17f, 0x2A1810); El(.10f, .28f, .175f, Gold); m.Skin(Surf.Paint); m.Pop(); } break;
                }
                case MeshId.Pot:
                {
                    int a = new[] { 0xC8643A, 0xE08A4A, 0xA84E32 }[v % 3]; m.Skin(Surf.Rock).Push().Move(0, -.42f, 0).Lathe(new[] { new Vector2(0, 0), new Vector2(.22f, 0), new Vector2(.40f, .24f), new Vector2(.42f, .42f), new Vector2(.32f, .62f), new Vector2(.2f, .72f), new Vector2(.26f, .82f), new Vector2(.18f, .80f), new Vector2(0, .7f) }, 14, (i, s) => i == 2 ? (s % 2 == 0 ? Cream : 0x2A1810) : i == 3 ? Gold : i > 6 ? 0x4A2414 : a).Pop(); m.Skin(Surf.Paint); break;
                }
                case MeshId.Boulder:
                    m.Skin(Surf.Rock).Ball(1, 22, (i, s) => (i * 7 + s * 3) % 5 == 0 ? 0xA85A34 : (i + s) % 3 == 0 ? 0xC97848 : 0xBA683E); for (int i = 0; i < 26; i++) { float y = 1 - (i + .5f) / 13, q = M.Sqrt(Math.Max(0, 1 - y * y)), g = i * 2.4f; m.Push().Move(M.Cos(g) * q * .9f, y * .9f, M.Sin(g) * q * .9f).Turn(i * 31, i * 57, 0).Box(.42f, .36f, .4f, i % 2 == 0 ? 0xD28A58 : 0x9C5230, .08f).Pop(); } m.Skin(Surf.Paint); break;
                case MeshId.Rival: m.Skin(Surf.Paint).Ball(.5f, 26, (i, s) => (s / 3 & 1) == 0 ? 0x8A3CE0 : 0xC79AFF); m.Push().Move(0, -.06f, 0).Turn(0, 0, 0).Lathe(new[] { new Vector2(.497f, 0), new Vector2(.515f, .06f), new Vector2(.497f, .12f) }, 28, (i, s) => Gold).Pop(); break;
                case MeshId.Model: m.Add(ModelBank.Get(v)); break;
                case MeshId.MagicGate: MagicGate(m, v); break;
                case MeshId.Flame:
                    // Tongues of fire around the back of a burning ball, which is one unit big. The ball itself stays free.
                    m.Skin(Surf.Paint, MeshData.Glow); for (int i = 0; i < 9; i++)
                    {
                        float big = 1 + .28f * ((i * 5 + v * 3) % 4 - 1.5f) / 1.5f; int c = v == 0 ? 0xFF6A1E : 0xFFC83A; m.Push().Turn(0, 0, i * 40 + v * 20).Move(0, v == 0 ? 1.0f : .93f, -.1f).Turn(-62, 0, 0).Size(1, big * (v == 0 ? 1.15f : .8f), 1);
                        m.Lathe(new[] { new Vector2(0, -.28f), new Vector2(.2f, -.12f), new Vector2(.25f, .12f), new Vector2(.15f, .5f), new Vector2(0, 1) }, 7, (k, s) => k >= 2 ? c : Col.Light(c, .3f)).Pop();
                    }
                    break;
                case MeshId.Basket:
                    // Hangs under the balloon ball, which is one unit big.
                    m.Skin(Surf.Thatch).Push().Move(0, -2.05f, 0).Lathe(new[] { new Vector2(0, 0), new Vector2(.34f, 0), new Vector2(.44f, .5f), new Vector2(.36f, .5f), new Vector2(0, .12f) }, 12, (i, s) => 0xC9853E).Pop(); m.Skin(Surf.Paint).Push().Move(0, -1.54f, 0).Ring(.42f, .05f, Red, 12, 5).Pop();
                    for (int i = 0; i < 4; i++) m.Push().Turn(0, i * 90 + 45, 0).Move(0, -1.56f, .41f).Turn(14, 0, 0).Cyl(.025f, .025f, 1.05f, Ink, 4).Pop(); break;
                case MeshId.HoleWall:
                    if (v == 2)
                    {
                        // The frame of one hole.
                        const float a = BallGame.Core.HoleWall.Half, h = BallGame.Core.HoleWall.High, t = BallGame.Core.HoleWall.Thick; m.Skin(Surf.Paint, MeshData.Glow); for (int s = -1; s <= 1; s += 2) m.Push().Move(s * (a + .03f), h * .5f, 0).Box(.1f, h, t * 2 + .1f, 0x7BF07A, 0).Pop();
                        m.Push().Move(0, h + .03f, 0).Box(a * 2 + .16f, .1f, t * 2 + .1f, 0x7BF07A, 0).Pop(); break;
                    }
                    m.Skin(Surf.Planks).Box(1, 1, 1, v == 0 ? 0xB9783C : 0xD9A05C, 0, 0xE8B878); break;
                case MeshId.Thorn:
                    m.Skin(Surf.Leaf).Push().Move(0, -5, 0).Cyl(.36f, .26f, 10.2f, 0x4E8A3A, 9).Pop(); m.Skin(Surf.Paint); for (int i = 0; i < 26; i++) m.Push().Move(0, -4.6f + i * .37f, 0).Turn(0, i * 137, 0).Turn(72, 0, 0).Move(0, .22f, 0).Cyl(.09f, 0, .42f, Cream, 5).Pop();
                    for (int i = 0; i < 6; i++) m.Push().Move(0, 5.2f, 0).Turn(0, i * 60, 0).Turn(48, 0, 0).Size(1, 1, .5f).Move(0, .3f, 0).Ball(.3f, 0xF0457F, 7).Pop(); m.Push().Move(0, 5.35f, 0).Ball(.24f, Gold, 8).Pop(); break;
            }
            return m;
        }

        /// <summary>The colour of each kind of magic gate.</summary>
        public static int FormColor(Form f) => f == Form.Giant ? 0xFF7A2E : f == Form.Tiny ? 0x5BE07A : f == Form.Balloon ? 0x3FB8FF : 0xFFF2A0;
        public const float GateUp = 1.6f, GateR = 4.2f;
        /// <summary>A round gate, centred on its middle. 0 to 3 is the ring, 4 to 7 the sign on top and 8 to 11 the swirl inside.</summary>
        static void MagicGate(MeshData m, int v)
        {
            var f = (Form)(v & 3); int c = FormColor(f), l = Col.Light(c, .45f); if (v < 4)
            {
                m.Push().Turn(90, 0, 0); m.Skin(Surf.Metal).Ring(GateR, .24f, 0xFFC93A, 36, 7); m.Skin(Surf.Paint, MeshData.Glow).Ring(GateR - .24f, .13f, c, 36, 6); m.Pop(); m.Skin(Surf.Paint);
                for (int i = 0; i < 8; i++) m.Push().Turn(0, 0, i * 45 + 22.5f).Move(0, GateR, 0).Turn(0, 0, 45).Box(.52f, .52f, .62f, Col.Dark(c, .15f), .08f, l).Pop(); return;
            }
            if (v >= 8)
            {
                m.Skin(Surf.Paint, MeshData.Glow); for (int i = 0; i < 18; i++) { float r = 1.5f + i % 6 * .42f; m.Push().Turn(0, 0, i * 63).Move(0, r, 0).Turn(0, 0, 90).Pill(.035f, .16f + .05f * (i % 3), i % 2 == 0 ? c : l, 5).Pop(); } return;
            }
            m.Push().Move(0, GateR + 1.05f, 0); if (f == Form.Balloon) { m.Size(.2f).Move(0, -4.4f, 0); Balloon(m, 1); } else { float r = f == Form.Giant ? 1f : f == Form.Tiny ? .34f : .6f; m.Skin(Surf.Paint).Ball(r, 18, (i, s) => (s / 3 & 1) == 0 ? c : Cream); if (f == Form.Tiny) m.Push().Turn(90, 0, 0).Ring(.7f, .07f, Gold, 18, 5).Pop(); }
            m.Pop();
        }
        static void Balloon(MeshData m, int v)
        {
            if (v >= 4)
            {
                // A paper lantern for the night sky.
                int a = new[] { 0xFFB53A, 0xFF7F50, 0xFFD766, 0xFF6FA8 }[v & 3]; m.Skin(Surf.Paint, MeshData.Glow).Lathe(new[] { new Vector2(0, -.7f), new Vector2(.45f, -.7f), new Vector2(.62f, -.2f), new Vector2(.66f, .4f), new Vector2(.45f, .85f), new Vector2(0, .95f) }, 10, (i, s) => i == 0 ? 0xFFF6D0 : i == 1 ? Col.Light(a, .55f) : i == 2 ? Col.Light(a, .25f) : a); return;
            }
            int[][] sets = { new[] { Red, Cream, Gold }, new[] { 0x1766C2, Cream, 0x25C0D8 }, new[] { 0x7A3CC8, Gold, 0xF0458A }, new[] { 0x1F9A50, Gold, Cream } }; var k = sets[v & 3]; var p = new Vector2[13];
            for (int i = 0; i < 13; i++) { float t = i / 12f, a = t * M.PI; p[i] = new Vector2(i == 12 ? 0 : 3.4f * M.Sin(.13f + a * .92f) * (t < .35f ? M.Lerp(.5f, 1, M.Smooth(t / .35f)) : 1), 1.9f + 7.2f * (1 - M.Cos(a)) * .5f); }
            m.Lathe(p, 24, (i, s) => i == 6 || i == 7 ? ((s & 1) == 0 ? k[2] : k[1]) : (s / 2 % 3) == 0 ? k[0] : (s / 2 % 3) == 1 ? k[1] : k[2]);
            m.Skin(Surf.Thatch).Lathe(new[] { new Vector2(0, -.9f), new Vector2(.6f, -.9f), new Vector2(.75f, .1f), new Vector2(.6f, .1f), new Vector2(0, -.2f) }, 10, (i, s) => 0xC9853E); m.Skin(Surf.Paint); for (int i = 0; i < 4; i++) m.Push().Turn(0, i * 90 + 45, 0).Move(0, 0, .68f).Turn(10, 0, 0).Cyl(.03f, .03f, 2.2f, Ink, 4).Pop();
        }
        /// <summary>A pole with a long flag that waves in the wind.</summary>
        public static MeshData Flag(int v)
        {
            int[] k = { Red, Gold, 0x1F9A50, 0x1766C2, 0xF0458A, 0xF07A2B }; int c = k[v % 6], d = v % 2 == 0 ? Cream : Gold; var m = New().Skin(Surf.Planks); m.Push().Move(0, -.9f, 0).Cyl(.07f, .055f, 4.1f, 0xF0D9A8, 8).Pop(); m.Skin(Surf.Metal).Push().Move(0, 3.28f, 0).Ball(.13f, 0xFFC93A, 9).Pop(); m.Skin(Surf.Cloth);
            const int n = 6; for (int f = 0; f < 2; f++) for (int i = 0; i < n; i++)
            {
                float a = i / (float)n, b = (i + 1) / (float)n; Vector3 P(float t, float y) => new Vector3(.05f + t * 1.7f, 3.1f - .15f * t - y * (1 - t * .75f), .10f * M.Sin(t * 6)); int col = i % 2 == 0 ? c : d; int s0 = (int)(a * 31), s1 = (int)(b * 31); var nr = new Vector3(0, .35f, f == 0 ? -1 : 1); nr = M.Norm(nr);
                int q0 = m.Raw(P(a, 0), nr, col, new Vector2(a, 0), s0), q1 = m.Raw(P(b, 0), nr, col, new Vector2(b, 0), s1), q2 = m.Raw(P(b, 1.05f), nr, col, new Vector2(b, .5f), s1), q3 = m.Raw(P(a, 1.05f), nr, col, new Vector2(a, .5f), s0); m.T.AddRange(f == 0 ? new[] { q0, q1, q2, q0, q2, q3 } : new[] { q0, q2, q1, q0, q3, q2 });
            }
            return m;
        }
        /// <summary>Wooden steps where animals stand and cheer.</summary>
        public static MeshData Perch()
        {
            var m = New().Skin(Surf.Planks); m.Push().Move(0, -.25f, 0).Box(3.6f, .5f, 4.2f, 0xE0A864, .08f, 0xF2C684).Pop(); for (int i = 0; i < 4; i++) { float x = (i & 1) * 2.8f - 1.4f, z = (i >> 1) * 3.4f - 1.7f; WorldMesh.Beam(m, new Vector3(x * 1.3f, -15, z * 1.3f), new Vector3(x, -.4f, z), .17f, 0x9A5E38); }
            m.Skin(Surf.Cloth); for (int s = -1; s <= 1; s += 2) { m.Push().Move(0, -.27f, s * 2.12f).Box(3.6f, .5f, .06f, Red, 0).Pop(); m.Push().Move(s * 1.82f, -.27f, 0).Box(.06f, .5f, 4.2f, Red, 0).Pop(); } m.Skin(Surf.Paint); for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 4; i++) m.Push().Move(i * .9f - 1.35f, -.27f, s * 2.17f).Turn(0, 0, 45).Box(.27f, .27f, .05f, i % 2 == 0 ? Gold : Cream, 0).Pop(); return m;
        }
        public static MeshData Stand()
        {
            var m = New(); for (int i = 0; i < 2; i++) { m.Skin(Surf.Planks).Push().Move(i * 3.4f, -.3f + i * .9f, 0).Box(3.4f, .5f, 17, 0xE0A864, .08f, 0xF2C684).Pop(); m.Skin(Surf.Cloth).Push().Move(i * 3.4f - 1.72f, -.32f + i * .9f, 0).Box(.06f, .5f, 17, Red, 0).Pop(); m.Skin(Surf.Paint); for (int k = 0; k < 14; k++) m.Push().Move(i * 3.4f - 1.77f, -.32f + i * .9f, -7.8f + k * 1.2f).Turn(45, 0, 0).Box(.05f, .28f, .28f, k % 2 == 0 ? Gold : Cream, 0).Pop(); }
            m.Skin(Surf.Planks); for (int i = 0; i < 6; i++) m.Push().Move((i & 1) * 5 - .7f, -8.4f, (i / 2 - 1) * 7.5f).Cyl(.22f, .22f, 8.2f, 0x9A5E38, 8).Pop(); m.Skin(Surf.Paint); return m;
        }

        static void Zebra(MeshData m)
        {
            int blk = 0x33262A; for (int i = 0; i < 4; i++) Leg(m, (i & 1) * .5f - .25f, (i & 2) * .4f - .4f, .62f, .1f, White, blk);
            for (int i = 0; i < 7; i++) { float z = -.66f + i * .22f, r = .42f - .05f * M.Abs(i - 3) * .6f; m.Push().Move(0, .98f, z).Turn(90, 0, 0).Move(0, -.11f, 0).Cyl(r, r, .22f, (i & 1) == 0 ? White : blk, 12).Pop(); }
            m.Push().Move(0, .98f, -.76f).Size(1, 1, .5f).Ball(.33f, White, 10).Pop();
            m.Push().Move(0, 1.12f, .7f).Turn(35, 0, 0); for (int i = 0; i < 4; i++) { m.Cyl(.24f - i * .015f, .23f - i * .015f, .17f, (i & 1) == 0 ? blk : White, 10); m.Move(0, .17f, 0); } m.Pop();
            m.Push().Move(0, 1.86f, 1.18f).Turn(75, 0, 0).Pill(.24f, .16f, White, 10).Pop(); m.Push().Move(0, 1.76f, 1.52f).Ball(.19f, blk, 9).Pop();
            Eye(m, .17f, 1.98f, 1.26f, .1f); m.Push().Move(0, 1.72f, .82f).Turn(35, 0, 0).Box(.08f, 1.0f, .2f, blk, .03f).Pop();
            for (int s = -1; s <= 1; s += 2) m.Push().Move(s * .17f, 2.12f, 1.0f).Turn(0, 0, -s * 15).Cyl(.07f, .02f, .24f, White, 6).Pop();
            m.Push().Move(0, 1.1f, -.95f).Turn(-150, 0, 0).Cyl(.05f, .07f, .5f, blk, 6).Pop();
        }
        static void Rhino(MeshData m)
        {
            int g = 0x8F8C99, d = 0x716E7D; m.Size(1.5f);
            for (int i = 0; i < 4; i++) Leg(m, (i & 1) * 1.1f - .55f, (i & 2) * .65f - .75f, .85f, .3f, d, 0x5A5766);
            m.Push().Move(0, 1.5f, -.1f).Size(1, .92f, 1.25f).Ball(1.05f, g, 16).Pop(); m.Push().Move(0, 1.35f, 1.25f).Size(1, .95f, 1.1f).Ball(.72f, g, 14).Pop();
            m.Push().Move(0, 1.08f, 1.85f).Size(1, .85f, 1).Ball(.52f, Col.Light(g, .15f), 12).Pop();
            m.Push().Move(0, 1.4f, 2.2f).Turn(25, 0, 0).Cyl(.2f, .02f, .85f, Cream, 9).Pop(); m.Push().Move(0, 1.75f, 1.75f).Turn(15, 0, 0).Cyl(.14f, .02f, .4f, Cream, 8).Pop();
            Eye(m, .36f, 1.65f, 1.75f, .17f);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Push().Move(s * .36f, 1.87f, 1.83f).Turn(0, 0, s * 22).Box(.36f, .09f, .1f, 0x3A3540, .02f).Pop();
                m.Push().Move(s * .5f, 1.95f, 1.1f).Turn(0, 0, -s * 25).Size(1, 1, .5f).Cyl(.2f, .04f, .45f, d, 8).Pop(); m.Push().Move(s * .2f, 1.1f, 2.33f).Ball(.07f, 0x3A3540, 6).Pop();
            }
            m.Push().Move(0, 1.7f, -1.4f).Turn(-140, 0, 0).Cyl(.06f, .05f, .6f, d, 6).Pop();
        }
        static void Wheel(MeshData m, float x, float y, float z, float r, float w, int hub) { m.Push().Move(x, y, z).Turn(0, 0, 90).Move(0, -w / 2, 0).Cyl(r, r, w, 0x2B2530, 12).Move(0, -.02f, 0).Cyl(r * .5f, r * .5f, w + .04f, hub, 8).Pop(); }
        static void Cart(MeshData m)
        {
            m.Push().Move(0, .72f, 0).Box(1.3f, .5f, 2.2f, Wood, .05f, 0x8A5426).Pop(); m.Push().Move(0, .92f, 0).Box(1.42f, .12f, 2.32f, Gold, .03f).Pop();
            for (int s = -1; s <= 1; s += 2) { Wheel(m, s * .76f, .42f, 0, .42f, .14f, Red); m.Push().Move(s * .42f, .62f, 1.5f).Turn(90, 0, 0).Cyl(.05f, .05f, .7f, 0x8A5426, 6).Move(0, -.4f, 0).Pop(); }
            var r = new Rng(3); int[] f = { 0xF07A2B, 0xE23B3B, 0x7CC043, Gold, 0xF07A2B };
            for (int i = 0; i < 18; i++) m.Push().Move(r.Range(-.45f, .45f), 1.08f + (i > 11 ? .24f : 0), r.Range(-.85f, .85f)).Ball(.21f, f[i % 5], 7).Pop();
        }
        static void Drum(MeshData m)
        {
            m.Lathe(new[] { new Vector2(0, 0), new Vector2(.72f, 0), new Vector2(.8f, .1f), new Vector2(1.0f, .75f), new Vector2(1.02f, .9f), new Vector2(1.02f, 1.05f), new Vector2(.94f, 1.12f), new Vector2(0, 1.12f) }, 20, (i, s) => i >= 5 ? Cream : i == 4 || i == 3 ? Gold : i == 1 ? Gold : (s % 4 < 2) ? Red : 0x8E1F2E);
            for (int i = 0; i < 10; i++) m.Push().Turn(0, i * 36, 0).Move(0, .5f, .91f).Turn(16, 0, (i & 1) * 40 - 20).Box(.05f, .75f, .05f, Cream, 0).Pop();
            m.Push().Move(0, 1.125f, 0).Cyl(.45f, .45f, .01f, 0xE8C99A, 16).Pop();
        }
        static void Matatu(MeshData m, int a, int b)
        {
            m.Push().Move(0, 1.05f, 0).Box(1.8f, 1.1f, 4f, a, .14f).Pop(); m.Push().Move(0, 1.9f, -.15f).Box(1.7f, .75f, 3.5f, a, .16f).Pop();
            for (int s = -1; s <= 1; s += 2)
            {
                m.Push().Move(s * .86f, 1.93f, -.2f); for (int i = 0; i < 4; i++) m.Push().Move(0, 0, -1.2f + i * .8f).Box(.06f, .48f, .64f, 0x27213F, .02f).Pop(); m.Pop();
                m.Push().Move(s * .905f, 1.15f, 0).Box(.03f, .3f, 3.7f, b, 0).Pop(); for (int i = 0; i < 9; i++) m.Push().Move(s * .925f, 1.15f, -1.6f + i * .4f).Turn(45, 0, 0).Box(.03f, .17f, .17f, (i & 1) == 0 ? Cream : Ink, 0).Pop();
                Wheel(m, s * .85f, .42f, 1.25f, .42f, .25f, Cream); Wheel(m, s * .85f, .42f, -1.25f, .42f, .25f, Cream);
                m.Push().Move(s * .6f, .95f, 2.0f).Size(1, 1, .4f).Ball(.2f, 0xFFF3B0, 9).Pop(); m.Push().Move(s * .65f, .95f, -2.0f).Box(.25f, .2f, .06f, Red, .02f).Pop();
            }
            m.Push().Move(0, 1.92f, 1.58f).Turn(-8, 0, 0).Box(1.5f, .52f, .06f, 0x27213F, .02f).Pop(); m.Push().Move(0, 1.92f, -1.92f).Box(1.4f, .5f, .06f, 0x27213F, .02f).Pop();
            m.Push().Move(0, .6f, 2.05f).Box(1.85f, .22f, .15f, Ink, .04f).Pop(); m.Push().Move(0, .6f, -2.05f).Box(1.85f, .22f, .15f, Ink, .04f).Pop();
            m.Push().Move(-.3f, 2.5f, -.6f).Box(.8f, .42f, .9f, 0x1766C2, .06f).Pop(); m.Push().Move(.4f, 2.45f, .3f).Box(.6f, .32f, .7f, Red, .06f).Pop(); m.Push().Move(0, 2.33f, -.2f).Box(1.5f, .07f, 2.6f, Ink, .01f).Pop();
        }
        static void Boda(MeshData m, int c)
        {
            for (int s = -1; s <= 1; s += 2) Wheel(m, 0, .36f, s * .72f, .36f, .15f, 0xB9BCC8);
            m.Push().Move(0, .66f, -.05f).Box(.3f, .3f, .95f, c, .08f).Pop(); m.Push().Move(0, .86f, -.35f).Box(.34f, .12f, .85f, 0x2B2530, .05f).Pop(); m.Push().Move(0, .7f, .66f).Turn(-22, 0, 0).Box(.1f, .9f, .1f, 0xB9BCC8, .02f).Pop();
            m.Push().Move(0, 1.12f, .52f).Box(.8f, .07f, .07f, 0x2B2530, .02f).Pop(); m.Push().Move(0, .95f, .72f).Ball(.14f, 0xFFF3B0, 8).Pop();
            m.Push().Move(0, 1.25f, -.15f).Turn(12, 0, 0).Pill(.2f, .2f, Gold, 9).Pop(); m.Push().Move(0, 1.78f, 0).Ball(.23f, c, 11).Pop(); m.Push().Move(0, 1.76f, .1f).Size(1, .7f, 1).Ball(.17f, 0x3B1E14, 9).Pop();
            for (int s = -1; s <= 1; s += 2) { m.Push().Move(s * .27f, 1.28f, .2f).Turn(65, 0, 0).Pill(.07f, .22f, Gold, 6).Pop(); m.Push().Move(s * .2f, .78f, 0).Turn(70, 0, 0).Pill(.09f, .22f, Navy, 6).Pop(); }
        }
        static void Bridge(MeshData m)
        {
            for (int i = 0; i < 12; i++) m.Push().Move(0, 0, -.5f + (i + .5f) / 12f).Box(1, 1, .072f, (i & 1) == 0 ? 0x9A6433 : 0x8A5729, 0, (i & 1) == 0 ? 0xC98F52 : 0xB97F45).Pop();
            for (int s = -1; s <= 1; s += 2) m.Push().Move(s * .49f, .6f, 0).Box(.02f, .3f, 1, Red, 0).Pop();
        }
        static void Snow(MeshData m)
        {
            m.Ball(.97f, 14, (i, s) => (i + s) % 4 == 0 ? 0xE3ECFB : 0xF8FBFF); var r = new Rng(9);
            for (int i = 0; i < 14; i++) { var q = m.Push().Turn(r.Range(0, 360f), r.Range(0, 360f), 0).Move(0, .82f, 0); q.Ball(r.Range(.2f, .34f), 0xF4F8FF, 7).Pop(); }
        }
        /// <summary>The wooden tower beside the track that carries a swinging pole. It stands on the ground far below.</summary>
        static void BoomTower(MeshData m)
        {
            int wood = 0x9A5E38; m.Skin(Surf.Planks);
            for (int i = 0; i < 4; i++) { float x = (i & 1) * 1.5f - .75f, z = (i >> 1) * 1.5f - .75f; WorldMesh.Beam(m, new Vector3(x * 1.7f, -15, z * 1.7f), new Vector3(x, 1.0f, z), .13f, wood); }
            for (int k = 0; k < 3; k++) for (int s = -1; s <= 1; s += 2) { float a = 1.0f + k * .13f, y = -2f - k * 3.2f; WorldMesh.Beam(m, new Vector3(-.75f * a, y, s * .75f * a), new Vector3(.75f * a, y + 2.6f, s * .75f * a), .08f, Col.Light(wood, .2f)); WorldMesh.Beam(m, new Vector3(s * .75f * a, y + 2.6f, -.75f * a), new Vector3(s * .75f * a, y, .75f * a), .08f, Col.Light(wood, .2f)); }
            m.Push().Move(0, 1.05f, 0).Box(2.1f, .22f, 2.1f, 0xD9A05C, .05f).Pop(); m.Skin(Surf.Paint).Push().Move(0, 1.2f, 0).Box(1.6f, .12f, 1.6f, Red, .05f).Pop();
            m.Skin(Surf.Planks).Push().Move(-1.1f, 1.1f, 0).Cyl(.2f, .16f, 2.6f, wood, 10).Pop(); m.Skin(Surf.Metal).Push().Move(-1.1f, 1.65f, 0).Cyl(.27f, .27f, .3f, Gold, 12).Pop(); m.Push().Move(-1.1f, 3.8f, 0).Ball(.24f, Gold, 10).Pop();
            m.Skin(Surf.Cloth).Push().Move(-1.1f, 3.3f, 0); m.Face(new Vector3(0, .3f, 0), new Vector3(1.3f, 0, 0), new Vector3(0, -.35f, 0), Red); m.Face(new Vector3(0, .3f, 0), new Vector3(0, -.35f, 0), new Vector3(1.3f, 0, 0), Red); m.Pop(); m.Skin(Surf.Paint);
        }
        static void Dhow(MeshData m, bool sail)
        {
            m.Skin(Surf.Planks);
            int h = 0x8A4B22; Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Push().Size(s, 1, 1);
                m.Quad(P(.9f, 1.1f, -2), P(.9f, 1.1f, 1.2f), P(.35f, 0, 1f), P(.35f, 0, -1.8f), h); m.Quad(P(.9f, 1.1f, 1.2f), P(0, 1.6f, 3.2f), P(0, .3f, 2.2f), P(.35f, 0, 1f), h);
                m.Quad(P(.95f, 1.12f, -2), P(.95f, 1.35f, -2), P(.95f, 1.35f, 1.2f), P(.95f, 1.12f, 1.2f), Gold); m.Quad(P(.95f, 1.12f, 1.2f), P(.95f, 1.35f, 1.2f), P(0, 1.85f, 3.25f), P(0, 1.62f, 3.25f), Gold); m.Quad(P(.95f, 1.35f, 1.2f), P(.95f, 1.35f, -2), P(.8f, 1.35f, -2), P(.8f, 1.35f, 1.2f), Gold); m.Pop();
            }
            m.Push().Move(0, 1.05f, -.6f).Box(1.7f, .1f, 3f, 0xD9A05C, 0).Pop(); m.Push().Move(0, .65f, -2f).Box(1.75f, 1.2f, .1f, h, .02f).Pop(); m.Push().Move(0, 1.1f, .3f).Cyl(.1f, .07f, 5f, 0x6B3A1A, 7).Pop();
            Vector3 a = P(0, 6.4f, -1.4f), b = P(0, 1.7f, 2.6f), c = P(.55f, 2.0f, -1.6f); m.Skin(Surf.Cloth); m.Face(a, b, c, Cream); m.Face(a, c, b, 0xF3E3C0); m.Skin(Surf.Planks);
            m.Push().Move(0, 4.05f, .6f).Turn(-40, 0, 0).Move(0, -3.2f, 0).Cyl(.07f, .05f, 6.4f, 0x6B3A1A, 6).Pop();
        }

        // ---------- scenery ----------
        public static MeshData Acacia(int v)
        {
            var m = New(); int g = v % 2 == 0 ? 0x5E9E3A : 0x7BAA3C; float h = 3.4f + v % 3 * .7f;
            m.Cyl(.28f, .16f, h, 0x7A4A28, 7); for (int i = 0; i < 3; i++) m.Push().Move(0, h * .72f, 0).Turn(0, i * 125, 0).Turn(48, 0, 0).Cyl(.11f, .07f, 1.7f, 0x7A4A28, 6).Pop();
            for (int i = 0; i < 4; i++) m.Push().Move(M.Cos(i * 1.7f) * 1.1f * (i > 0 ? 1 : 0), h + .2f + i % 2 * .35f, M.Sin(i * 1.7f) * 1.1f).Size(1.9f, .42f, 1.7f).Ball(1, i % 2 == 0 ? g : Col.Light(g, .15f), 10).Pop(); return m;
        }
        public static MeshData Baobab()
        {
            var m = New(); int b = 0x9A6B4A; m.Lathe(new[] { new Vector2(1.5f, 0), new Vector2(1.15f, .6f), new Vector2(1.1f, 2.6f), new Vector2(.8f, 3.6f), new Vector2(0, 4f) }, 11, (i, s) => (s & 1) == 0 ? b : Col.Dark(b, .1f));
            for (int i = 0; i < 6; i++) { m.Push().Move(0, 3.2f, 0).Turn(0, i * 60, 0).Turn(42 + i % 2 * 14, 0, 0).Cyl(.3f, .1f, 2.1f, b, 7).Move(0, 2.2f, 0).Size(.85f, .5f, .85f).Ball(.9f, 0x6FA544, 8).Pop(); } return m;
        }
        public static MeshData Bush(int c) { var m = New(); for (int i = 0; i < 3; i++) m.Push().Move(i * .55f - .55f, .3f, i % 2 * .3f).Size(1, .8f, 1).Ball(.5f + i % 2 * .15f, i == 1 ? Col.Light(c, .12f) : c, 8).Pop(); return m; }
        public static MeshData Rock(int c) { var m = New(); m.Push().Move(0, .4f, 0).Size(1.2f, .7f, 1).Lathe(new[] { new Vector2(0, -.7f), new Vector2(.8f, -.5f), new Vector2(1, .1f), new Vector2(.6f, .7f), new Vector2(0, .9f) }, 6, (i, s) => s % 2 == 0 ? c : Col.Dark(c, .1f), false).Pop(); return m; }
        public static MeshData Giraffe()
        {
            var m = New(); int y = 0xF6BE4F, b = 0xA9602A; for (int i = 0; i < 4; i++) Leg(m, (i & 1) * .6f - .3f, (i & 2) * .55f - .55f, 1.9f, .13f, y, b);
            m.Push().Move(0, 2.4f, 0).Turn(80, 0, 0).Pill(.55f, .5f, y, 12).Pop(); m.Push().Move(0, 2.6f, .75f).Turn(18, 0, 0).Cyl(.28f, .18f, 2.6f, y, 9).Pop(); m.Push().Move(0, 5.2f, 1.75f).Turn(75, 0, 0).Pill(.27f, .2f, y, 10).Pop(); m.Push().Move(0, 5.1f, 2.1f).Ball(.21f, Cream, 9).Pop(); Eye(m, .2f, 5.4f, 1.85f, .12f);
            for (int s = -1; s <= 1; s += 2) { m.Push().Move(s * .12f, 5.4f, 1.55f).Cyl(.04f, .04f, .35f, b, 6).Move(0, .38f, 0).Ball(.08f, b, 6).Pop(); m.Push().Move(s * .28f, 5.35f, 1.5f).Turn(0, 0, -s * 70).Cyl(.09f, .02f, .3f, y, 6).Pop(); }
            var r = new Rng(4); for (int i = 0; i < 14; i++) { float a = r.Range(-1.2f, 1.2f) + (i % 2) * M.PI; m.Push().Move(M.Cos(a) * .5f, 2.45f + M.Sin(a) * .42f, r.Range(-.6f, .6f)).Ball(.15f, b, 6).Pop(); }
            for (int i = 0; i < 8; i++) { float k = i / 8f; m.Push().Move((i % 2 * 2 - 1) * .2f, 2.9f + k * 2f, .85f + k * .62f).Ball(.1f, b, 6).Pop(); } return m;
        }
        public static MeshData Elephant()
        {
            var m = New(); int g = 0x9FA9B8, d = 0x8791A2; for (int i = 0; i < 4; i++) Leg(m, (i & 1) * 1.1f - .55f, (i & 2) * .6f - .7f, 1f, .3f, d, 0xE8DCC8);
            m.Push().Move(0, 1.75f, -.1f).Size(1, .95f, 1.2f).Ball(1.05f, g, 14).Pop(); m.Push().Move(0, 2.25f, 1.25f).Ball(.72f, g, 13).Pop(); Eye(m, .32f, 2.45f, 1.85f, .13f);
            for (int s = -1; s <= 1; s += 2) { m.Push().Move(s * .85f, 2.3f, 1.05f).Turn(0, s * 25, 0).Size(1, 1.15f, .18f).Ball(.62f, d, 11).Pop(); m.Push().Move(s * .3f, 1.85f, 1.85f).Turn(70, 0, 0).Cyl(.08f, .02f, .6f, Cream, 7).Pop(); }
            for (int i = 0; i < 5; i++) m.Push().Move(0, 2.05f - i * .3f, 1.95f + M.Sin(i * .8f) * .22f).Ball(.25f - i * .025f, g, 8).Pop(); return m;
        }
        public static MeshData Monkey()
        {
            var m = New(); int b = 0x8A4E2A, f = 0xF2C79A; m.Push().Move(0, .6f, 0).Size(1, 1.15f, .9f).Ball(.45f, b, 11).Pop(); m.Push().Move(0, .58f, .2f).Size(.7f, .9f, .6f).Ball(.42f, f, 9).Pop(); m.Push().Move(0, 1.35f, 0).Ball(.42f, b, 12).Pop(); m.Push().Move(0, 1.28f, .2f).Size(1, .85f, .7f).Ball(.35f, f, 10).Pop(); Eye(m, .15f, 1.45f, .36f, .09f);
            for (int s = -1; s <= 1; s += 2) { m.Push().Move(s * .44f, 1.4f, 0).Size(.5f, 1, 1).Ball(.17f, f, 8).Pop(); m.Push().Move(s * .55f, 1.0f, .05f).Turn(0, 0, s * 140).Pill(.11f, .28f, b, 7).Pop(); m.Push().Move(s * .25f, .15f, .15f).Turn(70, 0, 0).Pill(.13f, .15f, b, 7).Pop(); }
            m.Push().Move(0, .5f, -.5f).Turn(-60, 0, 0).Cyl(.07f, .05f, .8f, b, 6).Pop(); return m;
        }
        /// <summary>A gate over the track for the city: posts, a curved beam and a row of lanterns.</summary>
        public static MeshData LanternGate()
        {
            var m = New(); for (int s = -1; s <= 1; s += 2) { m.Skin(Surf.Metal).Push().Move(s * 5.4f, -16, 0).Cyl(.4f, .34f, 23.6f, 0x4A3AA8, 12).Pop(); m.Skin(Surf.Paint, MeshData.Glow); for (int i = 0; i < 4; i++) m.Push().Move(s * 5.4f, 1 + i * 1.7f, 0).Ring(.4f, .07f, i % 2 == 0 ? 0xFF4FA8 : 0x3FF0E8, 14, 6).Pop(); }
            for (int i = 0; i < 16; i++) { float a = i / 16f * 2 - 1, b = (i + 1) / 16f * 2 - 1, x = (a + b) * 2.7f, y = 7.4f + 1.5f * (1 - (a + b) * (a + b) * .25f); m.Skin(Surf.Metal).Push().Move(x, y, 0).Turn(0, 0, -(a + b) * 15).Box(.74f, .5f, .6f, 0x5A45C8, .08f).Pop(); m.Skin(Surf.Paint, MeshData.Glow).Push().Move(x, y, 0).Turn(0, 0, -(a + b) * 15); for (int f = -1; f <= 1; f += 2) m.Push().Move(0, 0, f * .32f).Box(.3f, .16f, .04f, i % 2 == 0 ? 0xFFD766 : 0x3FF0E8, 0).Pop(); m.Pop(); if (i % 3 == 1) { m.Skin(Surf.Paint).Push().Move(x, y - 1f, 0).Cyl(.02f, .02f, .8f, Ink, 4).Pop(); m.Skin(Surf.Paint, MeshData.Glow).Push().Move(x, y - 1.35f, 0).Size(1, .85f, 1).Ball(.42f, i % 2 == 0 ? 0xFF7F50 : 0xFFC24A, 10).Pop(); } }
            m.Skin(Surf.Paint); return m;
        }
        public static MeshData Lighthouse()
        {
            var m = New(); m.Lathe(new[] { new Vector2(1.5f, -.5f), new Vector2(1.35f, 1.4f), new Vector2(1.2f, 3.3f), new Vector2(1.05f, 5.2f), new Vector2(.9f, 7.1f), new Vector2(1.25f, 7.1f), new Vector2(1.25f, 7.4f), new Vector2(0, 7.4f) }, 18, (i, s) => i > 3 ? 0x3A4A78 : (i & 1) == 0 ? Red : White); m.Skin(Surf.Paint, MeshData.Glow).Push().Move(0, 7.4f, 0).Cyl(.65f, .65f, 1.1f, 0xFFF3B0, 14).Pop(); m.Skin(Surf.Paint).Push().Move(0, 8.5f, 0).Cyl(1f, .05f, .9f, Red, 16).Pop(); return m;
        }
        public static MeshData Cabin()
        {
            var m = New().Skin(Surf.Planks); m.Push().Move(0, 1.1f, 0).Box(3.4f, 2.4f, 3f, 0xA8683C, .05f).Pop(); for (int s = -1; s <= 1; s += 2) { m.Skin(Surf.Planks).Push().Move(s * 1.05f, 2.95f, 0).Turn(0, 0, -s * 40).Box(2.9f, .22f, 3.7f, 0x7A4A30, .05f).Pop(); m.Skin(Surf.Paint).Push().Move(s * 1.05f, 3.17f, 0).Turn(0, 0, -s * 40).Box(2.95f, .34f, 3.8f, 0xFBFDFF, .15f).Pop(); }
            m.Skin(Surf.Planks); for (int f = -1; f <= 1; f += 2) { m.Face(new Vector3(-1.7f * f, 2.25f, f * 1.5f), new Vector3(0, 3.7f, f * 1.5f), new Vector3(1.7f * f, 2.25f, f * 1.5f), 0x99603A); } m.Skin(Surf.Paint, MeshData.Glow); for (int s = -1; s <= 1; s += 2) m.Push().Move(s * .95f, 1.3f, 1.5f).Box(.75f, .75f, .1f, 0xFFD766, .03f).Pop(); m.Skin(Surf.Planks).Push().Move(0, .85f, 1.5f).Box(.75f, 1.6f, .12f, 0x5E3622, .03f).Pop(); m.Skin(Surf.Rock).Push().Move(-.9f, 3, -.6f).Box(.6f, 1.7f, .6f, 0x8C90A8, .05f).Pop(); m.Skin(Surf.Paint).Push().Move(-.9f, 3.9f, -.6f).Box(.72f, .2f, .72f, White, .08f).Pop(); return m;
        }
        public static MeshData IslandOf(int v)
        {
            var m = New(); m.Add(ModelBank.Get("island")); m.Push().Move(.9f, .85f, -.2f).Turn(0, v * 70, 0).Add(ModelBank.Get("palm" + v % 2)).Pop();
            if (v % 3 == 0) m.Push().Move(-2.1f, .55f, .7f).Turn(0, 140 + v * 40, 0).Size(.85f).Add(ModelBank.Get("palm" + (v + 1) % 2)).Pop(); if (v % 3 == 1) { m.Push().Move(-1.7f, .5f, 1.3f).Add(Parasol(v)).Pop(); m.Push().Move(-2.8f, .5f, .3f).Turn(0, 0, 0).Skin(Surf.Cloth).Box(.9f, .08f, 1.8f, v % 2 == 0 ? Red : 0x1766C2, .02f).Pop(); } if (v % 3 == 2) m.Push().Move(-1.6f, .5f, -.3f).Size(1.1f).Add(Hut()).Pop();
            return m;
        }
        public static MeshData Hut() { var m = New().Skin(Surf.Rock); m.Cyl(1.3f, 1.25f, 1.5f, 0xD98A55, 12); m.Skin(Surf.Thatch).Push().Move(0, 1.4f, 0).Cyl(1.95f, .1f, 1.8f, 0xE9BC5C, 14).Pop().Push().Move(0, 1.32f, 0).Cyl(2.05f, 1.7f, .32f, 0xC9963E, 14).Pop(); m.Skin(Surf.Planks).Push().Move(0, .6f, 1.2f).Box(.7f, 1.2f, .25f, 0x5A2C18, .04f).Pop(); m.Skin(Surf.Paint); for (int i = 0; i < 12; i++) m.Push().Turn(0, i * 30, 0).Move(0, 1.05f, 1.28f).Turn(0, 0, 45).Box(.2f, .2f, .05f, i % 2 == 0 ? Teal : Cream, 0).Pop(); return m; }
        public static MeshData Palm(int v)
        {
            var m = New(); float x = 0, y = 0; m.Push(); for (int i = 0; i < 6; i++) { m.Cyl(.24f - i * .02f, .2f - i * .02f, .8f, (i & 1) == 0 ? 0xA8713C : 0x96622F, 7); m.Move(0, .76f, 0).Turn(0, 0, v % 2 == 0 ? 5 : -5); } 
            for (int i = 0; i < 3; i++) m.Push().Turn(0, i * 120, 0).Move(.22f, -.12f, 0).Ball(.18f, 0x6B3F1E, 7).Pop();
            for (int i = 0; i < 8; i++) { m.Push().Turn(0, i * 45, 0); int g = (i & 1) == 0 ? 0x3FA34D : 0x58B85A; Vector3 P(float a, float b, float c) => new Vector3(a, b, c); m.Quad(P(-.1f, 0, 0), P(-.4f, .42f, 1), P(0, .55f, 1), P(0, .1f, 0), g); m.Quad(P(0, .1f, 0), P(0, .55f, 1), P(.4f, .42f, 1), P(.1f, 0, 0), g); m.Quad(P(-.4f, .42f, 1), P(-.12f, -.35f, 2.4f), P(0, -.25f, 2.4f), P(0, .55f, 1), g); m.Quad(P(0, .55f, 1), P(0, -.25f, 2.4f), P(.12f, -.35f, 2.4f), P(.4f, .42f, 1), g); int k = Col.Dark(g, .3f); m.Quad(P(0, .5f, 1), P(-.4f, .4f, 1), P(-.1f, -.04f, 0), P(0, .05f, 0), k); m.Quad(P(.4f, .4f, 1), P(0, .5f, 1), P(0, .05f, 0), P(.1f, -.04f, 0), k); m.Quad(P(0, -.27f, 2.4f), P(-.12f, -.37f, 2.4f), P(-.4f, .4f, 1), P(0, .5f, 1), k); m.Quad(P(.12f, -.37f, 2.4f), P(0, -.27f, 2.4f), P(0, .5f, 1), P(.4f, .4f, 1), k); m.Pop(); }
            m.Pop(); _ = x + y; return m;
        }
        public static MeshData Island(int v) { var m = New(); m.Lathe(new[] { new Vector2(5.2f, -.5f), new Vector2(4.3f, .15f), new Vector2(2.6f, .75f), new Vector2(0, 1f) }, 14, (i, s) => i == 0 ? 0xE9CF94 : 0xF8E4AE); m.Push().Move(.6f, .85f, .2f).Add(Palm(v)).Pop(); if (v % 2 == 0) { m.Push().Move(-1.9f, .5f, -1f).Turn(0, 80, 0).Size(.75f).Add(Palm(v + 1)).Pop(); m.Push().Move(-1.4f, .6f, 1.9f).Add(Parasol(v)).Pop(); } else m.Push().Move(-2, .5f, 1).Add(Rock(0xC9A77C)).Pop(); return m; }
        public static MeshData Parasol(int v) { var m = New(); int a = new[] { Red, 0x1766C2, 0x1F9A50, 0xF07A2B }[v & 3]; m.Cyl(.06f, .06f, 2.2f, 0xE8D3A8, 6); m.Push().Move(0, 1.9f, 0).Lathe(new[] { new Vector2(1.4f, 0), new Vector2(.9f, .4f), new Vector2(0, .65f) }, 12, (i, s) => (s & 1) == 0 ? a : Cream).Lathe(new[] { new Vector2(0, .5f), new Vector2(1.4f, 0) }, 12, (i, s) => Col.Dark(a, .2f)).Pop(); return m; }
        public static MeshData Boat() { var m = New(); Dhow(m, true); return m; }
        public static MeshData Flamingo() { var m = New(); int p = 0xFF7FA0; for (int s = -1; s <= 1; s += 2) m.Push().Move(s * .1f, 0, 0).Cyl(.03f, .03f, 1f, 0xE85C84, 5).Pop(); m.Push().Move(0, 1.2f, 0).Size(.8f, .75f, 1.2f).Ball(.4f, p, 10).Pop(); for (int i = 0; i < 6; i++) m.Push().Move(0, 1.35f + i * .17f, .4f + M.Sin(i * .9f) * .14f).Ball(.1f, p, 6).Pop(); m.Push().Move(0, 2.3f, .4f).Ball(.16f, p, 8).Pop(); m.Push().Move(0, 2.25f, .5f).Turn(110, 0, 0).Cyl(.07f, .02f, .28f, 0x33262A, 6).Pop(); return m; }
        public static MeshData Stall(int v)
        {
            var m = New(); int a = new[] { Red, 0x1766C2, 0x1F9A50, 0x7A3CC8 }[v & 3]; for (int i = 0; i < 4; i++) m.Push().Move((i & 1) * 2.4f - 1.2f, 0, (i & 2) - 1).Cyl(.07f, .07f, 2.4f, Wood, 6).Pop();
            m.Skin(Surf.Planks).Push().Move(0, .5f, 0).Box(2.4f, 1f, 1.5f, 0xD9954E, .05f, 0xB87A40).Pop(); m.Skin(Surf.Cloth); for (int i = 0; i < 8; i++) m.Push().Move(-1.4f + i * .4f, 2.5f, 0).Turn(18, 0, 0).Box(.4f, .08f, 2.7f, (i & 1) == 0 ? a : Cream, 0).Pop();
            m.Skin(Surf.Paint); int[] f = { 0xF07A2B, 0x7CC043, 0xE23B3B, Gold }; for (int i = 0; i < 16; i++) m.Push().Move(-1 + i % 8 * .29f, 1.12f, i / 8 * .5f - .25f).Ball(.19f, f[i / 2 % 4], 8).Pop(); return m;
        }
        /// <summary>A flat arch shape that looks towards +z, for doors and windows.</summary>
        static void Arch(MeshData m, float x, float y, float z, float w, float h, int c, bool round = true)
        {
            int n = round ? 5 : 1; float r = round ? w / 2 : 0; var q = new Vector3[n + 3]; q[0] = new Vector3(x + w / 2, y, z); for (int i = 0; i <= n; i++) { float a = i * M.PI / n; q[i + 1] = new Vector3(x + M.Cos(a) * w / 2, y + h - r + M.Sin(a) * r, z); } q[n + 2] = new Vector3(x - w / 2, y, z);
            for (int i = 1; i < n + 2; i++) m.Face(q[0], q[i], q[i + 1], c);
        }
        /// <summary>A market house: arched doors, shutters, a balcony and things on the roof. The far one leaves out what is too small to see.</summary>
        public static MeshData House(int v, bool far = false)
        {
            var m = New(); var r = new Rng((uint)v + 11); int a = new[] { 0xF0C27A, 0xE58A62, 0x7FC4B8, 0xF2E2B8, 0xD97A8E }[v % 5], trim = Col.Light(a, .4f), shut = new[] { 0x1766C2, 0x1F8A6E, 0xB8402E, 0x2C7FA8, 0x7A3CC8 }[v % 5], dark = 0x4A2A24; int floors = 1 + v % 3; float h = 1.0f + floors * 1.9f; bool tall = v % 2 == 1;
            m.Skin(Surf.Rock).Push().Move(0, h / 2, 0).Box(4f, h, 4f, a, far ? 0 : .16f).Pop(); m.Push().Move(0, .22f, 0).Box(4.24f, .45f, 4.24f, Col.Dark(a, .22f), 0).Pop(); m.Push().Move(0, h + .05f, 0).Box(4.36f, .3f, 4.36f, trim, 0).Pop();
            for (int f = 0; f < 4; f++)
            {
                m.Push().Turn(0, f * 90, 0); bool front = (f & 1) == 0;
                // Low wall around the roof, with a pointed middle on the front.
                m.Skin(Surf.Rock).Push().Move(0, h + .42f, 2.0f).Box(4.1f, .5f, .24f, a, 0).Pop(); if (front) { m.Push().Move(0, h + .75f, 2.0f).Box(1.5f, .55f, .24f, trim, far ? 0 : .08f).Pop(); } m.Push().Move(2.0f, h + .5f, 2.0f).Box(.46f, .85f, .46f, trim, 0).Move(0, .42f, 0).Cyl(.2f, .02f, .42f, trim, 6).Pop();
                m.Skin(Surf.Cloth).Push().Move(0, h - .38f, 2.02f).Box(3.9f, .26f, .05f, v % 2 == 0 ? Teal : Red, 0).Pop(); m.Skin(Surf.Paint); if (!far) for (int k = 0; k < 6; k++) { float x = -1.6f + k * .64f; m.Face(new Vector3(x + .17f, h - .38f, 2.055f), new Vector3(x, h - .27f, 2.055f), new Vector3(x - .17f, h - .38f, 2.055f), Gold); m.Face(new Vector3(x - .17f, h - .38f, 2.055f), new Vector3(x, h - .49f, 2.055f), new Vector3(x + .17f, h - .38f, 2.055f), Gold); }
                for (int y = 0; y < floors; y++)
                {
                    float y0 = .75f + y * 1.9f; bool balcony = front && y == 1;
                    for (int i = 0; i < 2; i++)
                    {
                        float x = i * 1.8f - .9f; if (y == 0 && front && i == 0) { m.Skin(Surf.Rock); Arch(m, x, .0f, 2.03f, 1.35f, 1.95f, trim); m.Skin(Surf.Planks); Arch(m, x, .0f, 2.045f, 1.05f, 1.78f, Col.Dark(shut, .1f)); if (far) continue; m.Skin(Surf.Metal).Push().Move(x + .3f, .85f, 2.08f).Ball(.06f, Gold, 5).Pop(); m.Skin(Surf.Rock).Push().Move(x, .08f, 2.3f).Box(1.5f, .18f, .6f, trim, .03f).Pop(); continue; }
                        float w0 = balcony ? .9f : .72f, low = balcony ? y0 - .25f : y0, hi = balcony ? 1.5f : 1.12f; m.Skin(Surf.Rock); Arch(m, x, low - .1f, 2.03f, w0 + .24f, hi + .22f, trim, !tall); m.Skin(Surf.Metal); Arch(m, x, low, 2.045f, w0, hi, r.Chance(.3f) ? 0xF6C25A : dark, !tall);
                        if (!balcony && !far) { m.Skin(Surf.Planks); for (int s = -1; s <= 1; s += 2) m.Push().Move(x + s * .52f, low + .45f, 2.1f).Turn(0, -s * 24, 0).Box(.36f, .95f, .05f, shut, 0).Pop(); if (r.Chance(.5f)) { m.Push().Move(x, low - .12f, 2.2f).Box(.8f, .2f, .28f, 0x9A5E38, 0).Pop(); m.Skin(Surf.Leaf); for (int k = 0; k < 3; k++) m.Push().Move(x - .25f + k * .25f, low + .04f, 2.2f).Ball(.13f, k == 1 ? 0xF0458A : 0x5FA83A, 5).Pop(); } }
                    }
                    if (balcony) { m.Skin(Surf.Planks).Push().Move(0, y0 - .38f, 2.45f).Box(3.5f, .14f, .95f, 0xB87A40, .02f).Pop(); m.Push().Move(0, y0 + .32f, 2.86f).Box(3.5f, .09f, .09f, shut, 0).Pop(); for (int k = 0; k < (far ? 0 : 8); k++) m.Push().Move(-1.7f + k * .486f, y0, 2.86f).Box(.06f, .62f, .06f, shut, 0).Pop(); }
                }
                if (front && v % 5 != 3) { m.Skin(Surf.Cloth); int c = new[] { Red, 0x1766C2, 0x1F9A50 }[v % 3]; for (int k = 0; k < 5; k++) m.Push().Move(.1f + k * .4f, 2.02f, 2.5f).Turn(24, 0, 0).Box(.4f, .06f, 1.1f, (k & 1) == 0 ? c : Cream, 0).Pop(); }
                m.Pop();
            }
            // Life on the roof.
            m.Skin(Surf.Paint); if (v % 3 == 0) { m.Skin(Surf.Metal).Push().Move(.9f, h + .2f, -.7f).Cyl(.62f, .62f, 1.1f, 0x3A4A5E, 12).Move(0, 1.1f, 0).Cyl(.62f, .1f, .25f, 0x4A5C72, 12).Pop(); }
            else if (v % 3 == 1) { m.Skin(Surf.Planks); for (int k = 0; k < 4; k++) m.Push().Move((k & 1) * 2.2f - 1.1f, h + .2f, (k >> 1) * 1.8f - .9f).Cyl(.06f, .06f, 1.7f, Wood, 5).Pop(); m.Skin(Surf.Cloth).Push().Move(0, h + 1.95f, 0).Box(2.7f, .08f, 2.3f, 0xF07A2B, 0).Pop(); }
            else { int[] cl = { Red, Cream, 0x1766C2, Gold }; for (int s = -1; s <= 1; s += 2) m.Skin(Surf.Planks).Push().Move(s * 1.4f, h + .2f, 0).Cyl(.05f, .05f, 1.5f, Wood, 5).Pop(); m.Skin(Surf.Cloth, 14); for (int k = 0; k < 4; k++) m.Push().Move(-1f + k * .68f, h + 1.25f, 0).Box(.55f, .75f, .04f, cl[k], 0).Pop(); }
            m.Skin(Surf.Paint); return m;
        }
        public static MeshData Bunting(int v) { var m = New(); int[] f = { Red, Gold, 0x1F9A50, 0x1766C2, 0xF07A2B, 0x7A3CC8 }; for (int s = -1; s <= 1; s += 2) m.Push().Move(s * 7f, -7, 0).Cyl(.12f, .1f, 13.6f, Wood, 7).Move(0, 13.6f, 0).Ball(.22f, Gold, 8).Pop(); for (int i = 0; i < 24; i++) { float x = -6.9f + i * .6f, k = x / 7f, y = 6.4f - 1.4f * (1 - k * k); int c = f[(i + v) % 6]; Vector3 a = new Vector3(x - .26f, y, 0), b = new Vector3(x + .26f, y, 0), d = new Vector3(x, y - .62f, 0); m.Face(a, b, d, c); m.Face(b, a, d, c); m.Push().Move(x, y, 0).Box(.62f, .04f, .04f, Cream, 0).Pop(); } return m; }
        /// <summary>A city tower in steps, with lit windows, light bands and something bright on the roof.</summary>
        public static MeshData Tower(int v, bool far = false)
        {
            var m = New(); var r = new Rng((uint)v + 50); int a = new[] { 0x3B2A8C, 0x5A2A8E, 0x2B3F9E, 0x6A2C7A }[v & 3], neon = new[] { 0xEF3E96, 0x25D0C8, 0xFFB53A, 0x9A6CFF }[(v + v / 4) & 3], neon2 = neon == 0x25D0C8 ? 0xFF58B0 : 0x35F0E6; float h = 11 + v * 5 % 13, w = 4 + v % 3 * .7f; int steps = 1 + v % 3; float y0 = 0, gap = 1.25f; bool round = v % 4 == 3;
            for (int k = 0; k < steps; k++)
            {
                float part = k == steps - 1 ? h - y0 : h * (steps == 2 ? .66f : k == 0 ? .5f : .28f), q = w * (1 - k * .2f), y1 = y0 + part;
                if (round) m.Skin(Surf.Metal).Push().Move(0, y0, 0).Cyl(q * .56f, q * .56f, part, a, 20, Col.Light(a, .1f)).Pop(); else m.Skin(Surf.Metal).Push().Move(0, y0 + part / 2, 0).Box(q, part, q, a, far ? 0 : .22f, Col.Light(a, .1f)).Pop();
                m.Skin(Surf.Paint, MeshData.Glow); if (round) m.Push().Move(0, y1 - .1f, 0).Cyl(q * .59f, q * .59f, .28f, neon, 20).Pop(); else m.Push().Move(0, y1, 0).Box(q + .22f, .26f, q + .22f, neon, 0).Pop();
                int rows = (int)((part - .7f) / gap), cols = round ? 12 : 4;
                if (round) { for (int y = 0; y < rows; y++) for (int i = 0; i < cols; i++) { if (r.Chance(.28f)) continue; Win(m, i * 360f / cols, 0, y0 + 1 + y * gap, q * .56f * M.Cos(M.PI / 20) + .06f, .52f, ref r); } }
                else for (int f = 0; f < 4; f++)
                {
                    for (int y = 0; y < rows; y++) { if (v % 5 == 2) { if (!r.Chance(.25f)) Win(m, f * 90, 0, y0 + 1 + y * gap, q / 2 + .02f, q * .78f, ref r); } else for (int i = 0; i < cols; i++) if (!r.Chance(.3f)) Win(m, f * 90, (i - 1.5f) * q * .215f, y0 + 1 + y * gap, q / 2 + .02f, q * .15f, ref r); }
                    // Thin ribs between the windows catch the light.
                    if (v % 5 != 2 && !far) { m.Skin(Surf.Metal).Push().Turn(0, f * 90, 0); for (int i = -1; i <= 1; i++) m.Push().Move(i * q * .215f, y0 + part / 2, q / 2 + .05f).Box(.1f, part - .5f, .12f, Col.Light(a, .22f), 0).Pop(); m.Pop(); }
                }
                y0 = y1;
            }
            float t = w * (1 - (steps - 1) * .2f); m.Push().Move(0, h, 0);
            switch (v % 4)
            {
                case 0: m.Skin(Surf.Metal).Push().Cyl(.12f, .04f, 3.2f, Cream, 6).Pop(); m.Skin(Surf.Paint, MeshData.Glow); for (int k = 0; k < 3; k++) m.Push().Move(0, .8f + k * .8f, 0).Ring(.42f - k * .1f, .05f, neon2, 12, 5).Pop(); m.Push().Move(0, 3.2f, 0).Ball(.17f, Red, 7).Pop(); break;
                case 1: m.Skin(Surf.Leaf); for (int k = 0; k < 5; k++) m.Push().Move(M.Cos(k * 1.26f) * t * .28f, .35f, M.Sin(k * 1.26f) * t * .28f).Size(1, .8f, 1).Ball(.55f + k % 2 * .18f, k % 2 == 0 ? 0x2E9A6A : 0x3FB87A, 7).Pop(); m.Skin(Surf.Paint, MeshData.Glow); for (int k = 0; k < 4; k++) m.Push().Move((k & 1) * t * .7f - t * .35f, .9f, (k >> 1) * t * .7f - t * .35f).Ball(.13f, 0xFFE48A, 6).Pop(); break;
                case 2: // A big star sign on two posts.
                    m.Skin(Surf.Metal); for (int s = -1; s <= 1; s += 2) m.Push().Move(s * .6f, 0, 0).Cyl(.07f, .07f, 1.3f, 0x8A7AD8, 5).Pop(); m.Skin(Surf.Paint, MeshData.Glow); for (int side = -1; side <= 1; side += 2) { m.Push().Move(0, 2.1f, 0).Turn(0, side > 0 ? 0 : 180, 0); var star = StarLine(1.4f, .78f, 4); for (int k = 0; k < star.Length; k++) { var u = star[(k + 1) % star.Length]; var q = star[k]; m.Face(new Vector3(0, 0, .1f), new Vector3(u.X, u.Y, .02f), new Vector3(q.X, q.Y, .02f), Col.Mix(0xFFB53A, 0xFFE07A, M.Clamp01(.5f + q.Y * .4f))); } m.Pop(); } break;
                default: m.Skin(Surf.Metal).Push().Size(1, .55f, 1).Ball(t * .5f, Col.Light(a, .3f), 12).Pop(); m.Skin(Surf.Paint, MeshData.Glow).Push().Move(0, t * .27f, 0).Cyl(.09f, .03f, 1.6f, neon2, 6).Pop(); break;
            }
            m.Pop(); m.Skin(Surf.Paint); return m;
        }
        /// <summary>One lit window. A wide one is a whole band of light.</summary>
        static void Win(MeshData m, float turn, float x, float y, float z, float w, ref Rng r)
        {
            int c = r.Chance(.62f) ? 0xFFD766 : r.Chance(.5f) ? 0xFF8FC0 : 0x7FE3E8; if (r.Chance(.3f)) c = Col.Dark(c, .35f); w /= 2; m.Skin(Surf.Paint, MeshData.Glow).Push().Turn(0, turn, 0); m.Quad(new Vector3(x + w, y - .34f, z), new Vector3(x + w, y + .34f, z), new Vector3(x - w, y + .34f, z), new Vector3(x - w, y - .34f, z), c); m.Pop();
        }
        public static MeshData Lamp(int v) { var m = New(); m.Cyl(.12f, .08f, 4f, Navy, 8); m.Skin(Surf.Paint, MeshData.Glow).Push().Move(0, 4.3f, 0).Lathe(new[] { new Vector2(.15f, -.45f), new Vector2(.42f, -.2f), new Vector2(.42f, .25f), new Vector2(.15f, .5f), new Vector2(0, .5f) }, 10, (i, s) => (i == 0 || i >= 2) ? Red : (v % 2 == 0 ? 0xFFE48A : 0xFFB3D4)).Pop(); return m; }
        public static MeshData Pine(int v) { var m = New(); m.Cyl(.22f, .18f, .9f, 0x7A5236, 7); for (int i = 0; i < 3; i++) { float y = .7f + i * 1.05f, r = 1.45f - i * .38f; m.Push().Move(0, y, 0).Lathe(new[] { new Vector2(0, 0), new Vector2(r, 0), new Vector2(r * .55f, .75f), new Vector2(0, 1.6f) }, 9, (k, s) => k == 2 || (s + v) % 3 == 0 && k == 1 ? White : 0x2F8A6E).Pop(); } return m; }
        public static MeshData Ice(int v) { var m = New().Skin(Surf.Metal); for (int i = 0; i < 4; i++) m.Push().Move(M.Cos(i * 2.1f + v) * .7f, 0, M.Sin(i * 2.1f + v) * .7f).Turn(i * 6 - 9, 0, 10 - i * 7).Lathe(new[] { new Vector2(.5f, 0), new Vector2(.42f, 1f + i * .4f), new Vector2(0, 1.7f + i * .5f) }, 5, (k, s) => (s & 1) == 0 ? 0x9FD8F5 : 0xD5F0FF, false).Pop(); return m; }
        public static MeshData Mountain(int body, int cap) { var m = New(); m.Lathe(new[] { new Vector2(34, 0), new Vector2(23, 9), new Vector2(13, 19), new Vector2(7, 25), new Vector2(4.5f, 27), new Vector2(0, 26.4f) }, 13, (i, s) => i >= 3 || i == 2 && s % 3 != 0 ? cap : (s & 1) == 0 ? body : Col.Dark(body, .08f), false); return m; }

        // ---------- pick-ups and extras ----------
        /// <summary>The outline of a star with five round points, clockwise from the top.</summary>
        public static Vector2[] StarLine(float outer, float inner, int round)
        {
            var l = new System.Collections.Generic.List<Vector2>(); Vector2 P(int k) { float a = k * M.PI / 5, r = (k & 1) == 0 ? outer : inner; return new Vector2(M.Sin(a) * r, M.Cos(a) * r); }
            for (int k = 0; k < 10; k++)
            {
                Vector2 b = P(k), a = P(k + 9), c = P(k + 1); if ((k & 1) == 1) { l.Add(b); continue; }
                a = Vector2.Lerp(b, a, .42f); c = Vector2.Lerp(b, c, .42f); for (int i = 0; i <= round; i++) { float u = i / (float)round; l.Add(Vector2.Lerp(Vector2.Lerp(a, b, u), Vector2.Lerp(b, c, u), u)); }
            }
            return l.ToArray();
        }
        /// <summary>A thick gold coin with a round edge and a raised star on both sides.</summary>
        public static MeshData CoinMesh()
        {
            var m = New().Skin(Surf.Metal); m.Push().Turn(90, 0, 0).Move(0, -.08f, 0).Lathe(new[] { new Vector2(0, .035f), new Vector2(.32f, .035f), new Vector2(.35f, .0f), new Vector2(.43f, 0), new Vector2(.47f, .04f), new Vector2(.47f, .12f), new Vector2(.43f, .16f), new Vector2(.35f, .16f), new Vector2(.32f, .125f), new Vector2(0, .125f) }, 22, (i, s) => i == 0 || i == 8 ? 0xFFBE1E : i == 1 || i == 7 ? 0xF29A12 : i == 4 ? 0xFFC93A : 0xFFDC5A).Pop();
            var star = StarLine(.27f, .150f, 3); for (int s = -1; s <= 1; s += 2) for (int i = 0; i < star.Length; i++)
            {
                Vector3 P(int k, float z) { var v = star[k % star.Length]; return new Vector3(v.X, v.Y, z * s); } Vector3 o = new Vector3(0, 0, .10f * s), a0 = P(i, .062f), a1 = P(i + 1, .062f), b0 = P(i, .04f), b1 = P(i + 1, .04f); int c = Col.Mix(0xFFD850, 0xFFF4B0, M.Clamp01(.5f + a0.Y * 2.4f - a0.X * s * 1.2f)); var z = Vector2.Zero;
                if (s < 0) { m.Quad(o, a0, a1, o, c, z, z, z, z); m.Quad(a0, b0, b1, a1, 0xD9840E, z, z, z, z); } else { m.Quad(o, a1, a0, o, c, z, z, z, z); m.Quad(a1, b1, b0, a0, 0xD9840E, z, z, z, z); }
            }
            return m;
        }
        public static MeshData PowerMesh(PowerKind k)
        {
            var m = New();
            if (k == PowerKind.Magnet) { for (int i = 0; i <= 8; i++) { float a = M.PI + M.PI * i / 8; m.Push().Move(M.Cos(a) * .3f, M.Sin(a) * .3f, 0).Ball(.13f, Red, 8).Pop(); } for (int s = -1; s <= 1; s += 2) { m.Push().Move(s * .3f, 0, 0).Cyl(.13f, .13f, .2f, Red, 9).Move(0, .2f, 0).Cyl(.135f, .135f, .16f, 0xE8ECF5, 9).Pop(); } }
            else if (k == PowerKind.Shield) { m.Push().Size(1, 1, .4f).Lathe(new[] { new Vector2(0, -.55f), new Vector2(.3f, -.2f), new Vector2(.42f, .15f), new Vector2(.4f, .42f), new Vector2(0, .48f) }, 12, (i, s) => (s / 3 & 1) == 0 ? 0x2F7BE0 : 0x66A8F5).Pop(); m.Push().Move(0, .05f, .14f).Box(.12f, .5f, .08f, Cream, .02f).Box(.45f, .12f, .08f, Cream, .02f).Pop(); }
            else { var p = new[] { new Vector2(.12f, .58f), new Vector2(-.3f, -.06f), new Vector2(-.03f, -.06f), new Vector2(-.14f, -.58f), new Vector2(.3f, .12f), new Vector2(.03f, .12f) }; Vector3 A(int i, float z) => new Vector3(p[i % 6].X, p[i % 6].Y, z); foreach (var t in new[] { 0, 5, 1, 1, 5, 2, 2, 5, 4, 2, 4, 3 }) { } int[] tr = { 0, 1, 5, 1, 2, 5, 2, 4, 5, 2, 3, 4 }; for (int i = 0; i < 12; i += 3) { m.Face(A(tr[i], -.1f), A(tr[i + 1], -.1f), A(tr[i + 2], -.1f), Gold); m.Face(A(tr[i], .1f), A(tr[i + 2], .1f), A(tr[i + 1], .1f), Gold); m.Face(A(tr[i], -.1f), A(tr[i + 2], -.1f), A(tr[i + 1], -.1f), Gold); m.Face(A(tr[i], .1f), A(tr[i + 1], .1f), A(tr[i + 2], .1f), Gold); } for (int i = 0; i < 6; i++) { m.Quad(A(i, -.1f), A(i + 1, -.1f), A(i + 1, .1f), A(i, .1f), 0xE08A10); m.Quad(A(i, .1f), A(i + 1, .1f), A(i + 1, -.1f), A(i, -.1f), 0xE08A10); } }
            return m;
        }
        public static MeshData LanternPiece() { var m = New(); m.Lathe(new[] { new Vector2(0, -.5f), new Vector2(.3f, -.45f), new Vector2(.3f, -.35f), new Vector2(.24f, -.3f), new Vector2(.36f, 0), new Vector2(.24f, .3f), new Vector2(.32f, .35f), new Vector2(.12f, .55f), new Vector2(0, .58f) }, 12, (i, s) => i == 3 || i == 4 ? (s % 3 == 0 ? 0xE08A10 : 0xFFF0A0) : 0xC96A12); m.Push().Move(0, .66f, 0).Turn(90, 0, 0).Ring(.12f, .03f, 0xC96A12, 12, 5).Pop(); return m; }
        public static MeshData FinishArch()
        {
            var m = New(); for (int s = -1; s <= 1; s += 2) { for (int i = 0; i < 9; i++) m.Push().Move(s * 3.9f, -1 + i, 0).Cyl(.36f, .36f, 1, (i & 1) == 0 ? Red : Cream, 16).Pop(); m.Skin(Surf.Metal); for (int i = 0; i < 8; i++) m.Push().Move(s * 3.9f, i, 0).Ring(.36f, .06f, 0xFFC93A, 16, 6).Pop(); m.Skin(Surf.Paint); }
            m.Push().Move(0, 8.1f, 0).Box(8.8f, 1.3f, .4f, Red, .08f).Pop(); for (int f = -1; f <= 1; f += 2) for (int i = 0; i < 16; i++) for (int j = 0; j < 2; j++) m.Push().Move(-4.125f + i * .55f, 7.6f + j * 1f, f * .21f).Box(.52f, .26f, .02f, ((i + j) & 1) == 0 ? Cream : Ink, 0).Pop();
            for (int s = -1; s <= 1; s += 2) m.Skin(Surf.Metal).Push().Move(s * 3.9f, 9.0f, 0).Ball(.5f, 0xFFC93A, 16).Pop(); return m;
        }
    }
}
