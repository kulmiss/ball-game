using System.Numerics;

namespace BallGame.Core
{
    /// <summary>The five little islands on the journey map.</summary>
    public static class MapArt
    {
        public static MeshData Island(int w)
        {
            var m = new MeshData(); var t = Theme.All[w]; int top = w == 1 ? 0xF8E4AE : w == 3 ? 0x5A35C8 : t.Ground, rock = w == 4 ? 0x7F9CCB : w == 3 ? 0x35188A : w == 1 ? 0xD9B87A : 0xB06A34;
            m.Lathe(new[] { new Vector2(0, -3.4f), new Vector2(2.2f, -2.6f), new Vector2(4.6f, -.9f), new Vector2(6.2f, -.35f), new Vector2(6.4f, 0), new Vector2(6.0f, .18f), new Vector2(0, .3f) }, 22, (i, s) => i >= 4 ? top : i == 3 ? Col.Dark(top, .12f) : (s & 1) == 0 ? rock : Col.Dark(rock, .1f));
            void Put(MeshData p, float x, float z, float sc, float yaw = 0) { m.Push().Move(x, .22f, z).Turn(0, yaw, 0).Size(sc).Add(p).Pop(); }
            // A small loop of track on every island.
            for (int i = 0; i < 9; i++) { float x = -3.4f + i * .85f, z = -3.1f + 1.1f * M.Sin(i * .8f); m.Push().Move(x, .5f, z).Turn(0, -M.Cos(i * .8f) * 38, 0).Box(1.05f, .3f, 1.15f, t.Side, .04f, t.Track).Pop(); }
            switch (w)
            {
                case 0: Put(Props.Acacia(0), -3.2f, 1.6f, .95f); Put(Props.Baobab(), 2.9f, 2.2f, .85f); Put(Props.Giraffe(), .2f, 1.2f, .62f, 150); Put(Props.Elephant(), 2.8f, -.9f, .55f, 200); Put(Props.Hut(), -.8f, 3.6f, .7f); Put(Props.Bush(0x8DAA3E), -4.2f, -.6f, .8f); break;
                case 1: Put(Props.Palm(0), -3f, 1.6f, .95f); Put(Props.Palm(1), 3.4f, 2.4f, 1.05f); Put(Props.Parasol(0), .4f, 1.0f, .85f); Put(Props.Parasol(1), 2.4f, -.8f, .75f); Put(Props.Boat(), -.6f, 4.2f, .75f, 60); Put(Props.Flamingo(), -3.2f, -.9f, .8f, 150); break;
                case 2: Put(Props.House(0), -3f, 2.4f, .7f); Put(Props.House(2), .6f, 3.6f, .8f); Put(Props.House(1), 3.7f, 1.8f, .65f); Put(Props.Stall(0), -1.3f, .3f, .85f, 180); Put(Props.Stall(2), 2.1f, -.4f, .85f, 170); Put(Props.Parasol(3), -4.2f, -.4f, .8f); break;
                case 3: Put(Props.Tower(0), -3f, 2f, .42f); Put(Props.Tower(3), -.6f, 3.4f, .52f); Put(Props.Tower(5), 2f, 2.4f, .4f); Put(Props.Tower(8), 4.1f, 1f, .32f); Put(Props.For(MeshId.Matatu, 2), .2f, -.4f, .75f, 80); Put(Props.Lamp(0), -4.3f, -.6f, .7f); Put(Props.Lamp(1), 3.6f, -1.4f, .7f); break;
                default: m.Push().Move(.4f, .1f, 2.2f).Size(.13f, .27f, .1f).Add(Props.Mountain(0x8E9CCB, 0xFFFFFF)).Pop(); Put(Props.Pine(0), -3.7f, .6f, .8f); Put(Props.Pine(1), 3.9f, .2f, .85f); Put(Props.Pine(2), -2.4f, -.9f, .6f); Put(Props.Ice(0), 2.3f, -1.1f, .8f); Put(Props.LanternPiece(), .4f, 1.2f, 1.3f); break;
            }
            return m;
        }
    }
}
