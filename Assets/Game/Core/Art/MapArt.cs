using System.Collections.Generic;
using System.Numerics;

namespace BallGame.Core
{
    /// <summary>The five little islands on the journey map.</summary>
    public static class MapArt
    {
        /// <summary>The snowy summit at the end of the journey.</summary>
        static void Peak(MeshData m)
        {
            var ring = new[] { new Vector2(3.9f, .1f), new Vector2(3.1f, 1.5f), new Vector2(2.3f, 3.1f), new Vector2(1.6f, 4.6f), new Vector2(1.0f, 5.7f), new Vector2(.75f, 5.95f), new Vector2(0, 5.8f) };
            m.Skin(Surf.Rock).Push().Move(.4f, .1f, 3.0f).Size(1, 1, .7f).Lathe(ring, 26, (k, s) => k >= 3 || k == 2 && s % 3 != 0 || k == 1 && s % 5 == 0 ? 0xFBFDFF : Col.Mix(0x7F8FC4, 0x9AA8D6, .5f + .5f * M.Sin(s * 1.9f))).Pop(); m.Skin(Surf.Paint);
        }
        public static MeshData Island(int w)
        {
            var m = new MeshData(); var t = Theme.All[w]; int top = w == 1 ? 0xFBE3AC : w == 3 ? 0x3A2580 : t.Ground, rock = w == 4 ? 0x8FA6D0 : w == 3 ? 0x35188A : w == 1 ? 0xD9B87A : 0xB06A34;
            m.Skin(Surf.Rock).Lathe(new[] { new Vector2(0, -3.6f), new Vector2(1.7f, -2.9f), new Vector2(3.6f, -1.9f), new Vector2(5.4f, -.95f), new Vector2(6.3f, -.4f) }, 40, (k, s) => Col.Mix(rock, Col.Dark(rock, .25f), .5f + .5f * M.Sin(s * 2.4f + k * 1.7f)));
            m.Skin(w == 0 ? Surf.Grass : w == 3 ? Surf.Metal : w == 4 ? Surf.Paint : Surf.Rock).Lathe(new[] { new Vector2(6.3f, -.4f), new Vector2(6.5f, -.08f), new Vector2(6.1f, .16f), new Vector2(4f, .26f), new Vector2(0, .3f) }, 48, (k, s) => k == 0 ? Col.Dark(top, .1f) : top);
            void Put(MeshData p, float x, float z, float sc, float yaw = 0) { m.Push().Move(x, .22f, z).Turn(0, yaw, 0).Size(sc).Add(p).Pop(); }
            MeshData B(string n) => ModelBank.Get(n); var parts = new List<Part>();
            void Beasts(Beast k, float x, float z, float sc, float yaw, bool happy = false) { parts.Clear(); Critters.Pose(k, new Vector3(x, .28f, z), M.AxisAngle(Vector3.UnitY, yaw * M.Deg), sc, 1.1f + x, .1f, 0, happy ? -.35f : 0, .2f, parts); foreach (var q in parts) m.Add(ModelBank.Get(q.Variant), q.P, q.Q, q.Scale.X); }
            // A small loop of track on every island.
            for (int i = 0; i < 13; i++) { float x = -3.7f + i * .62f, z = -3.2f + 1.0f * M.Sin(i * .55f); m.Skin(t.Rail).Push().Move(x, .52f, z).Turn(0, -M.Cos(i * .55f) * 40, 0).Box(.74f, .34f, 1.5f, t.Curb, .05f).Pop(); m.Skin(t.Deck).Push().Move(x, .60f, z).Turn(0, -M.Cos(i * .55f) * 40, 0).Box(.76f, .26f, 1.16f, (i % 4) == 1 ? t.BandA : (i % 4) == 2 ? t.BandB : t.Track, 0).Pop(); }
            m.Skin(Surf.Paint);
            switch (w)
            {
                case 0: Put(B("acacia0"), -3.6f, 1.9f, .95f); Put(B("baobab"), 3.7f, 2.4f, .62f); Beasts(Beast.Giraffe, .4f, 2.2f, .8f, 160); Beasts(Beast.Elephant, 2.0f, -.4f, .78f, 205); Beasts(Beast.Zebra, -2.0f, .1f, .8f, 150); Put(Props.Hut(), -.9f, 4.3f, .8f); Put(B("rock1"), -5.0f, -.6f, .8f); break;
                case 1: Put(B("palm0"), -3.4f, 2.0f, 1.0f); Put(B("palm1"), 3.9f, 2.2f, 1.05f); Put(Props.Lighthouse(), .6f, 3.6f, .62f); Put(Props.Parasol(0), -.9f, .7f, .85f); Put(Props.Parasol(1), 2.4f, -.6f, .8f); Beasts(Beast.Flamingo, -3.9f, -.7f, .95f, 150); Beasts(Beast.Flamingo, -2.6f, -.2f, .85f, 200); Beasts(Beast.Monkey, .7f, .2f, .95f, 175, true); break;
                case 2: Put(Props.House(0), -3.3f, 2.8f, .72f); Put(Props.House(2), .5f, 4.0f, .85f); Put(Props.House(1), 4.0f, 2.2f, .68f); Put(Props.Stall(0), -1.6f, .3f, .9f, 180); Put(Props.Stall(2), 3.9f, -.6f, .85f, 170); Beasts(Beast.Camel, 1.3f, .4f, .8f, 200); Beasts(Beast.Monkey, -3.6f, -.4f, .95f, 165, true); break;
                case 3: Put(Props.Tower(0), -3.4f, 2.4f, .42f); Put(Props.Tower(3), -.6f, 3.8f, .52f); Put(Props.Tower(5), 2.4f, 2.8f, .4f); Put(Props.Tower(6), 4.6f, 1.2f, .3f); Put(Props.For(MeshId.Matatu, 2), .4f, -.2f, .85f, 80); Put(Props.Lamp(0), -4.4f, -.8f, .75f); Put(Props.Lamp(1), 4.0f, -1.6f, .75f); Beasts(Beast.Monkey, -2.6f, -.2f, .95f, 165, true); break;
                default: Peak(m); Put(B("pine0"), -4.2f, 1.2f, .75f); Put(B("pine1"), 4.4f, .8f, .8f); Put(B("pine1"), -5.0f, -.8f, .55f); Put(Props.Cabin(), 2.4f, -.4f, .62f, 195); Put(Props.Ice(0), 5.0f, -1.1f, .7f); Beasts(Beast.Gorilla, -1.6f, -.6f, 1.05f, 170, true); break;
            }
            return m;
        }
    }
}
