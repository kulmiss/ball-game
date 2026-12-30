using System;
using System.Collections.Generic;

namespace BallGame.Core
{
    /// <summary>
    /// The 20 levels of Goldgrass Plains. Each one is written by hand around one idea of its own.
    /// </summary>
    public sealed partial class LevelBuilder
    {
        struct Card
        {
            public string Title, Say; public Goal Goal; public Look Look; public Place Place; public Action<LevelBuilder> Body;
            public Card(string title, string say, Goal goal, Look look, Place place, Action<LevelBuilder> body) { Title = title; Say = say; Goal = goal; Look = look; Place = place; Body = body; }
        }
        static readonly Card[] WorldOne =
        {
            new Card("First Light", "Roll to the finish", Goal.Finish, Look.Morning, Place.Plain, b => b.FirstLight()),
            new Card("River Stones", "Hop from stone to stone", Goal.Finish, Look.Day, Place.River, b => b.RiverStones()),
            new Card("Hammer Village", "Smash the pots, dodge the hammers", Goal.Finish, Look.Day, Place.Village, b => b.HammerVillage()),
            new Card("Canyon Leap", "Bounce over the canyon", Goal.Finish, Look.Day, Place.Canyon, b => b.CanyonLeap()),
            new Card("Sunset Sprint", "Finish before the time is up", Goal.Clock, Look.Sunset, Place.Plain, b => b.SunsetSprint()),
            new Card("Golden Trail", "Collect enough coins", Goal.Coins, Look.Day, Place.Forest, b => b.GoldenTrail()),
            new Card("Cave of Lamps", "Find your way in the dark", Goal.Finish, Look.Cave, Place.Cave, b => b.CaveOfLamps()),
            new Card("Zebra Crossing", "Let the zebras pass", Goal.Finish, Look.Morning, Place.Plain, b => b.ZebraCrossing()),
            new Card("Pot Party", "Smash and grab all you can", Goal.Finish, Look.Sunset, Place.Canyon, b => b.PotParty()),
            new Card("The Rival", "Beat the purple ball", Goal.Rival, Look.Morning, Place.Forest, b => b.TheRival()),
            new Card("Geyser River", "Roll past before the water shoots up", Goal.Finish, Look.Mist, Place.River, b => b.GeyserRiver()),
            new Card("The Storm", "Steer against the wind", Goal.Finish, Look.Storm, Place.Plain, b => b.TheStorm()),
            new Card("Rolling Logs", "Logs are coming down the hill", Goal.Finish, Look.Day, Place.Forest, b => b.RollingLogs()),
            new Card("Runaway Rock", "Outrun the giant rock", Goal.Escape, Look.Sunset, Place.Canyon, b => b.RunawayRock()),
            new Card("Night Ridge", "A thin track and no rails", Goal.Finish, Look.Night, Place.Plain, b => b.NightRidge()),
            new Card("Shield Gates", "Take the open side", Goal.Finish, Look.Sunset, Place.Village, b => b.ShieldGates()),
            new Card("Canyon Dive", "Down to the bottom in time", Goal.Clock, Look.Morning, Place.Canyon, b => b.CanyonDive()),
            new Card("Rival in the Rain", "The purple ball wants revenge", Goal.Rival, Look.Storm, Place.River, b => b.RivalInTheRain()),
            new Card("Moonlight Feast", "Grab all you can", Goal.Finish, Look.Night, Place.Village, b => b.MoonlightFeast()),
            new Card("Rumble the Rhino", "Reach the finish before Rumble catches you", Goal.Escape, Look.Sunset, Place.Plain, b => b.Rumble()),
        };

        void WorldOneBody()
        {
            var c = WorldOne[lv.Number - 1]; lv.Title = c.Title; lv.Say = c.Say; lv.Goal = c.Goal; lv.Look = c.Look; lv.Place = c.Place; c.Body(this); foreach (var a in _later) a();
        }

        // ---------- pieces with exact sizes ----------
        void Road(int len, float railL = Curb, float railR = Curb) => Go(len, 0, Flat, width, true, railL, railR);
        /// <summary>A bend to the right, or to the left below zero.</summary>
        void Curve(float deg, int len, float railL = Curb, float railR = Curb, bool coins = true) { int s = S; Go(len, deg * M.Deg, Flat, width, true, railL, railR); if (coins) Coins(s + 4, S - 4); }
        void Tilt(int len, float deg, float turn = 0) => Go(len, turn * M.Deg, deg * M.Deg, width, true);
        void Safe() { Road(12); Checkpoint(7); }
        /// <summary>A spring, and a gap that it throws the ball over. drop is how much lower the other side is.</summary>
        void SpringOver(int gap, float up, float drop, bool coins = true)
        {
            float w = width; Road(8); int s = S; float fly = (up + M.Sqrt(up * up + 2 * 26 * drop)) / 26; lv.Obstacles.Add(new Spring(s - 1.3f, lv.At(s - 1.3f), (gap + 3.8f) / fly, up)); Hop(gap, drop);
            if (coins)
            {
                // The coins hang exactly where the spring throws the ball: it leaves 2.7 before the edge, with its middle half a metre up.
                var row = new List<Coin>(); float y0 = lv.At(s - 2.7f).P.Y + .5f; for (int i = 0; i < 6; i++) { float at = M.Lerp(s + 1, S, i / 5f), t = (at - s + 2.7f) * fly / (gap + 3.8f); var p = lv.At(at).At(0, .75f); p.Y = Math.Max(p.Y, y0 + up * t - 13 * t * t); row.Add(new Coin { P = p, S = at }); }
                coinGroups.Add(row);
            }
            width = Math.Min(w + .5f, 3.8f); Road(12); width = w; Go(4, 0, Flat, w, true);
        }
        // These may ask for a place on a piece of track that comes after them, so they are put down when the whole track is there.
        readonly List<Action> _later = new List<Action>();
        void DashAt(float s) => _later.Add(() => lv.Obstacles.Add(new Dash(s, lv.At(s))));
        void PotsAt(float s, float x, int wide) => _later.Add(() => { var f = lv.At(s); f.P = f.At(x, 0); lv.Obstacles.Add(new Pots(s, lv, f, wide)); });
        /// <summary>Small islands of track with water or air between them.</summary>
        void Stones(int n, int len, int gap, float half, float sway = 0)
        { float w = width; for (int i = 0; i < n; i++) { Hop(gap, .8f); width = half; int s = S; Go(len, i % 2 == 0 ? sway * M.Deg : -sway * M.Deg, Flat, half, true, 0, 0); CoinRow(s + 1, S - 1, 0, 0, 2); } Hop(gap, .8f); width = w; Road(10); }
        void Wave(int n, float deg) { for (int i = 0; i < n; i++) { int s = S; Go(8, 0, deg * M.Deg, width, true); Go(10, 0, -deg * M.Deg, width, true); CoinRow(s + 6, S - 4, 0, 0, 4); } Go(8, 0, Flat, width, true); }

        // ---------- magic gates ----------
        /// <summary>The ball is a giant here and smashes everything: obstacles with pots in front of them.</summary>
        void GiantRun(params ObstacleKind[] things)
        {
            Road(8); int a = S; Road(10); for (int i = 0; i < things.Length; i++)
            {
                int s = S; PotsAt(s + 3, i % 2 == 0 ? .8f : -.8f, 3); Road(13); float at = s + 10; var f = lv.At(at); var k = things[i];
                Obstacle o = k == ObstacleKind.Hammer ? new Hammer(at, f) : k == ObstacleKind.Gate ? new ShieldGate(at, f) : (Obstacle)new SpinBar(at, f); Put(o, k == ObstacleKind.Gate ? 4.2f : 3); CoinRow(s + 5, S, -1.5f, 1.5f, 4);
            }
            Road(8); lv.Zones.Add(new Zone { A = a, B = S, Form = Form.Giant }); Road(12);
        }
        /// <summary>The ball is tiny here. Each entry holds the places of the holes in one wall. Between the walls the track is a thin plank.</summary>
        void TinyRun(float rail, params float[][] walls)
        {
            float w = width; Road(8); int a = S; Road(12); for (int i = 0; i < walls.Length; i++)
            {
                float at = S; _later.Add(MakeWall(at, walls[i])); Road(8); int s = S; Go(5, 0, Flat, .95f, true, rail, rail); Go(12, (i % 2 == 0 ? 14 : -14) * M.Deg, Flat, .95f, true, rail, rail); Go(5, 0, Flat, w, true, rail, rail); CoinRow(s + 2, S - 2, 0, 0, 6); Road(10);
            }
            lv.Zones.Add(new Zone { A = a, B = S, Form = Form.Tiny }); Road(8);
        }
        Action MakeWall(float s, float[] x) => () => lv.Obstacles.Add(new HoleWall(s, lv.At(s), x));
        /// <summary>The ball is a balloon here and floats over a long gap. The poles stand left and right in turn.</summary>
        void BalloonRun(int gap, float drop, int poles, float sway = 1.5f)
        {
            float w = width; Road(8); int a = S; Road(8); int s = S; Hop(gap, drop); float ph = r.Chance(.5f) ? 0 : M.PI; width = Math.Max(w, 3.5f); Road(8); int n = gap / 3; var g = new List<Coin>();
            for (int i = 0; i < n; i++) { float at = M.Lerp(s + 1, S - 7, i / (n - 1f)), x = sway * M.Sin(ph + (at - s) * .17f); g.Add(new Coin { P = lv.At(at).At(x, 2.6f), S = at }); } coinGroups.Add(g);
            for (int i = 0; i < poles; i++) { float at = s + gap * (i + 1f) / (poles + 1); float x = sway * M.Sin(ph + (at - s) * .17f); var f = lv.At(at); lv.Obstacles.Add(new Thorn(at, f, x > 0 ? x - 2.5f : x + 2.5f)); }
            lv.Zones.Add(new Zone { A = a, B = S, Form = Form.Balloon }); Road(14); width = w; Go(4, 0, Flat, w, true);
        }

        // ---------- the levels ----------
        void FirstLight()
        {
            width = 3.7f; int s = S; Road(26); CoinRow(s + 4, S - 2, 0, 0, 6); Curve(35, 28); Road(8); Curve(-40, 30); Safe();
            Tilt(12, -9); Tilt(12, 7); Tilt(10, -2.2f); PotsAt(S + 7, 0, 3); s = S; Road(24); CoinRow(s + 12, S - 2, -1.4f, 1.4f, 5); Curve(28, 24); Road(10);
        }
        void RiverStones()
        {
            Curve(-24, 20); Stones(3, 11, 3, 2.9f, 6); Safe(); Curve(30, 24); Stones(4, 9, 3, 2.6f, 9); Safe(); Curve(-18, 16); Stones(5, 7, 3, 2.3f, 7);
        }
        void HammerVillage()
        {
            PotsAt(S + 3, 0, 3); Road(10); Hazard(ObstacleKind.Hammer, 1, true); Curve(32, 22); Road(6); PotsAt(S - 2, -1.2f, 3); Road(10); Hazard(ObstacleKind.Hammer, 2, false); Safe();
            GiantRun(ObstacleKind.Hammer, ObstacleKind.Hammer, ObstacleKind.Hammer); Curve(-30, 20); PotsAt(S + 5, 0, 4); Road(16);
        }
        void CanyonLeap()
        {
            Curve(20, 18); SpringOver(13, 12, 1); Curve(-30, 24); SpringOver(17, 14, 3); Safe(); Curve(34, 24); Ramp(); SpringOver(14, 13, 0); SpringOver(20, 15, 4); Safe(); Curve(-20, 18); SpringOver(18, 17, -1.5f);
        }
        void SunsetSprint()
        {
            width = 3.5f; int s = S; Road(14); DashAt(s + 4); Curve(30, 26); s = S; Road(20); DashAt(s + 4); CoinRow(s + 8, S, 0, 0, 5); Tilt(12, -10); Tilt(10, -2.2f); Hazard(ObstacleKind.SpinBar, 1, true); Safe();
            Curve(-42, 30); s = S; Road(18); DashAt(s + 3); Ramp(); Curve(26, 22); Hazard(ObstacleKind.SpinBar, 2, true); Safe(); s = S; Road(26); DashAt(s + 3); DashAt(s + 14); CoinRow(s + 6, S - 2, -1, 1, 7); Tilt(12, -9); Tilt(10, -2.2f); lv.TimeLimit = 31;
        }
        void GoldenTrail()
        {
            lv.Goal = Goal.Coins; Curve(22, 20); Split(); Coins(S - 6, S - 1); Curve(-34, 24); Narrow(); Safe(); int s = S; Road(30); CoinRow(s + 2, s + 14, -2.2f, 2.2f, 7); CoinRow(s + 16, s + 28, 2.2f, -2.2f, 7); BalloonRun(34, 2, 2);
            Safe(); Wave(2, 6); Curve(30, 24); s = S; Road(18); CoinRow(s + 1, S - 1, -2, -2, 5); CoinRow(s + 1, S - 1, 2, 2, 5);
        }
        void CaveOfLamps()
        {
            Curve(14, 14); Road(8); int a = S + 4; Road(6); Curve(-36, 26); Curve(34, 26); TinyRun(.14f, new[] { 0f }, new[] { -1.4f, 1.4f }); Safe(); HiddenPath(); Curve(-26, 22); int s = S; Road(16, 0, 0); Coins(s + 2, S - 2); Safe();
            Hazard(ObstacleKind.Hammer, 2, false); Curve(28, 22); Tilt(12, -8); Tilt(12, -2.2f); Road(4); lv.Tunnels.Add((a, S - 4)); Road(10);
        }
        void ZebraCrossing()
        {
            Curve(-20, 18); Hazard(ObstacleKind.Zebra, 1, true); Road(8); Curve(30, 22); Hazard(ObstacleKind.Zebra, 2, false); Safe(); Tilt(10, 7); Tilt(12, -9); Tilt(8, -2.2f); Hazard(ObstacleKind.Zebra, 2, false);
            Split(); Safe(); Hazard(ObstacleKind.Zebra, 3, false); Curve(-24, 18);
        }
        void PotParty()
        {
            lv.TimeLimit = 28; width = 4f; for (int k = 0; k < 6; k++)
            {
                int s = S; Road(26); PotsAt(s + 12, k % 2 == 0 ? -1.4f : 1.4f, 3 + k % 2); CoinRow(s + 2, S - 2, -2.8f, -2.8f, 7); CoinRow(s + 2, S - 2, 2.8f, 2.8f, 7);
                if (k % 3 == 0) Curve(k == 0 ? 32 : -32, 22); else if (k % 3 == 1) { Tilt(10, 7); Tilt(12, -10); Tilt(8, -2.2f); } else { DashAt(S + 3); Road(8); Curve(20, 18); }
            }
            lv.Zones.Add(new Zone { A = 130, B = 210, Form = Form.Giant }); lv.Powers.Add(new PowerUp { P = lv.At(50).At(0, .9f), S = 50, Kind = PowerKind.Magnet });
        }
        void TheRival()
        {
            lv.RivalPace = 12.4f; width = 3.7f; int s = S; Road(18); CoinRow(s + 3, S - 2, -1.6f, -1.6f, 5); Curve(36, 28); s = S; Road(16); DashAt(s + 5); Curve(-40, 30); Wave(2, 7); Safe(); Curve(24, 20); Ramp(); Curve(-30, 24); Hazard(ObstacleKind.Hammer, 1, true); Safe();
            s = S; Road(18); DashAt(s + 4); CoinRow(s + 8, S - 1, 1.2f, -1.2f, 5); Tilt(12, -9, 20); Tilt(12, -2.2f); Curve(28, 22); Road(12);
        }
        void GeyserRiver()
        {
            Curve(22, 18); Hazard(ObstacleKind.Geyser, 1, true); Road(8); Curve(-28, 22); Hazard(ObstacleKind.Geyser, 2, false); Safe(); Stones(3, 9, 3, 2.6f, 5); Hazard(ObstacleKind.Geyser, 2, false); Safe(); Curve(30, 22); Hazard(ObstacleKind.Geyser, 3, false); Power(S - 2, 0); Curve(-16, 14);
        }
        void TheStorm()
        {
            lv.Wind = 8.5f; Curve(-20, 18); int s = S; Road(22); Coins(s + 3, S - 3); Go(6, 0, Flat, width, true, 0, 0); s = S; Road(18, 0, 0); CoinRow(s + 2, S - 2, 0, 0, 5); Road(6); Power(S - 2, 0); Safe(); Curve(34, 26); s = S; Go(24, -14 * M.Deg, Flat, width, true, 0, 0); CoinRow(s + 3, S - 3, 0, 0, 5); Safe();
            Hill(); s = S; Road(22, 0, Curb); Coins(s + 3, S - 3); Safe(); Curve(-30, 24, 0, 0); Road(10); s = S; Road(20, Curb, 0); Coins(s + 3, S - 3); Curve(18, 16);
        }
        void RollingLogs()
        {
            width = 3.6f; Curve(18, 18); Hazard(ObstacleKind.Log, 1, true); Safe(); Curve(-30, 22); Hazard(ObstacleKind.Log, 2, false); Safe(); GiantRun(ObstacleKind.SpinBar, ObstacleKind.Hammer, ObstacleKind.SpinBar); Curve(26, 20); Hazard(ObstacleKind.Log, 2, false); Power(S - 2, 0); Safe(); Curve(-22, 18);
        }
        void RunawayRock()
        {
            lv.Boss = BossKind.Boulder; width = 3.8f; int s = S; Road(18); CoinRow(s + 6, S, 0, 0, 5); Curve(30, 26); Tilt(12, -10); Tilt(12, -2.2f); PotsAt(S + 5, 0, 4); Road(14); Curve(-38, 28); Checkpoint(4); s = S; Road(16); DashAt(s + 4); SpringOver(14, 13, 2);
            Curve(26, 22); Checkpoint(4); PotsAt(S + 6, -1.3f, 3); PotsAt(S + 10, 1.3f, 3); Road(18); Tilt(14, -11, -18); Tilt(12, -2.2f); Checkpoint(4); s = S; Road(16); DashAt(s + 3); CoinRow(s + 6, S, -1.5f, 1.5f, 5); Curve(-20, 18);
        }
        void NightRidge()
        {
            Curve(-18, 16); float w = width; Go(8, 0, Flat, 2.0f, true, 0, 0); Curve(30, 26, 0, 0); Curve(-34, 28, 0, 0); Go(8, 0, Flat, w, true); Safe(); Go(8, 0, Flat, 1.7f, true, 0, 0); Curve(-24, 24, 0, 0); int s = S; Road(12, 0, 0); CoinRow(s + 1, S - 1, 0, 0, 4); Curve(28, 24, 0, 0); Go(8, 0, Flat, w, true); Power(S - 2, 0); Safe();
            TinyRun(.1f, new[] { -1.5f }, new[] { 1.5f });
        }
        void ShieldGates()
        {
            Curve(20, 18); Hazard(ObstacleKind.Gate, 1, true); PotsAt(S + 4, 0, 3); Road(10); Curve(-30, 22); Hazard(ObstacleKind.Gate, 2, false); Safe(); GiantRun(ObstacleKind.Gate, ObstacleKind.Hammer, ObstacleKind.Gate); Safe(); Curve(28, 20); Hazard(ObstacleKind.Gate, 3, false); Power(S - 2, 0); Curve(-18, 16);
        }
        void CanyonDive()
        {
            width = 3.5f; int s = S; Road(12); DashAt(s + 4); Tilt(12, -13); Tilt(14, -13, 30); Tilt(12, -2.2f); SpringOver(18, 12, 6); Safe(); Tilt(12, -12, -34); Tilt(14, -12, -10); Tilt(10, -2.2f); Hazard(ObstacleKind.SpinBar, 1, true); Curve(36, 26); Ramp(); Safe();
            s = S; Road(12); DashAt(s + 3); Tilt(14, -14, 14); Tilt(12, -2.2f); BalloonRun(40, 8, 3); Curve(-24, 20); s = S; Road(14); DashAt(s + 3); lv.TimeLimit = 34;
        }
        void RivalInTheRain()
        {
            lv.RivalPace = 12.8f; lv.Wind = 4.5f; width = 3.5f; Road(10); Curve(-30, 24); int s = S; Road(12); DashAt(s + 4); Stones(3, 11, 3, 2.9f, 5); Curve(34, 26); Hazard(ObstacleKind.Hammer, 1, false); Safe(); s = S; Road(14); DashAt(s + 4); SpringOver(16, 13, 2); Curve(-28, 22); Hazard(ObstacleKind.Geyser, 1, false); Safe();
            Wave(2, 7); s = S; Road(14); DashAt(s + 4); Curve(26, 22); Stones(2, 11, 3, 2.9f, 4); Road(8);
        }
        void MoonlightFeast()
        {
            lv.TimeLimit = 28; width = 4f; Road(6); for (int k = 0; k < 3; k++)
            {
                int s = S; Road(24); CoinRow(s + 1, S - 1, -2.7f, 2.7f, 9); CoinRow(s + 1, S - 1, 2.7f, -2.7f, 9); if (k == 0) lv.Powers.Add(new PowerUp { P = lv.At(S - 2).At(0, .9f), S = S - 2, Kind = PowerKind.Magnet });
                if (k == 1) BalloonRun(30, 2, 0); else SpringOver(16, 15, 1); s = S; Curve(k % 2 == 0 ? 34 : -34, 26, Curb, Curb, false); CoinRow(s + 2, S - 2, -2, -2, 8); CoinRow(s + 2, S - 2, 2, 2, 8); s = S; Road(14); DashAt(s + 4);
            }
        }
        void Rumble()
        {
            width = 3.7f; Road(16); PotsAt(S - 3, 0, 4); Curve(28, 24); Hazard(ObstacleKind.Hammer, 1, true); int s = S; Road(12); DashAt(s + 4); Curve(-36, 28); Checkpoint(4); SpringOver(15, 13, 2); Hazard(ObstacleKind.Zebra, 1, true); Curve(24, 20); Checkpoint(4); PotsAt(S + 5, 1.2f, 3); PotsAt(S + 9, -1.2f, 3); Road(16);
            Hazard(ObstacleKind.Gate, 1, true); Tilt(12, -10, 20); Tilt(12, -2.2f); Ramp(); Checkpoint(4); s = S; Road(14); DashAt(s + 4); Curve(-28, 22); Hazard(ObstacleKind.Hammer, 1, true); Hazard(ObstacleKind.Geyser, 1, true); Road(8); Power(S - 3, 0);
        }
    }
}
