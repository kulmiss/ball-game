using System.Collections.Generic;

namespace BallGame.Core
{
    /// <summary>Colours of one world.</summary>
    public sealed class Theme
    {
        public string Name = "", BossName = "", Story = "";
        public int SkyTop, SkyMid, SkyLow, Fog, Sun, SunLight, Ambient;
        public int Track, Track2, Side, Border, TriA, TriB, Curb, Ramp;
        public int Ground, Ground2;
        /// <summary>What the track and its rails are made of, and the colours of the painted bands.</summary>
        public Surf Deck = Surf.Planks, Rail = Surf.Planks; public int BandA = 0xD8382E, BandB = 0x128F84, Gem = 0xFFC421, Leg = 0x9A5E38, Edge = 0x5A2A14;
        public float FogStart = 45, FogEnd = 190;
        public float SunYaw = -35, SunPitch = 48;
        /// <summary>Names the sky, so that it is built only once.</summary>
        public string Key = "";
        /// <summary>Tints the hills and clouds in the sky, and lets them fade into the haze.</summary>
        public int Cast = 0xFFFFFF; public float Haze; public float SkySun = 19;
        public bool Rain, Flies, Stars, Lines;

        static readonly Dictionary<string, Theme> Made = new Dictionary<string, Theme>();
        /// <summary>The colours of a level: its world, at its time of day and in its weather.</summary>
        public static Theme For(LevelData lv) { lock (Made) return Make(lv); }   // levels are made on another thread
        static Theme Make(LevelData lv)
        {
            string key = lv.World + "-" + lv.Look + "-" + lv.Place; if (Made.TryGetValue(key, out var t)) return t; t = (Theme)All[lv.World].MemberwiseClone(); t.Key = lv.World + "-" + lv.Look; if (lv.World == 3) t.Lines = t.Stars = true;
            if (lv.World == 0) switch (lv.Place)
            {
                case Place.River: t.Track = 0xF2E2B8; t.Track2 = 0xE8D3A0; t.BandA = 0x1F8FC4; t.BandB = 0xF0593E; t.Gem = 0xFFF6E0; t.Border = 0x1597AC; t.TriB = 0xF0593E; t.Curb = 0xFFF3DC; t.Side = 0xB98450; t.Edge = 0x7A5A34; break;
                case Place.Village: t.Deck = Surf.Cloth; t.Track = 0xE9A23C; t.Track2 = 0xE0932E; t.BandA = 0x3B2F8C; t.BandB = 0xC8322E; t.Border = 0x3B2F8C; t.TriA = 0xFFF0D0; t.TriB = 0xFFC421; t.Curb = 0xC97A44; t.Edge = 0x7A3010; break;
                case Place.Canyon: t.Deck = Surf.Rock; t.Track = 0xF3CDA0; t.Track2 = 0xE9BC8C; t.BandA = 0x0F8478; t.BandB = 0xB8432C; t.Border = 0xB8432C; t.TriA = 0xFFF0D0; t.TriB = 0x1FA394; t.Curb = 0xDE8E5A; t.Side = 0xA85630; t.Edge = 0x8A4A2A; break;
                case Place.Forest: t.Track = 0xC99A5C; t.Track2 = 0xBB8A4E; t.BandA = 0xF08A24; t.BandB = 0x2F8A3E; t.Border = 0x2F7A38; t.TriA = 0xFFD75A; t.TriB = 0xF08A24; t.Curb = 0xA9CF62; t.Side = 0x6E4A2A; break;
                case Place.Cave: t.Deck = Surf.Metal; t.Rail = Surf.Metal; t.Track = 0x7466C8; t.Track2 = 0x685AB8; t.BandA = 0x25D0C8; t.BandB = 0xE85AB0; t.Border = 0x3A2C80; t.TriA = 0xFFC421; t.TriB = 0x25D0C8; t.Curb = 0xA890F0; t.Side = 0x35286E; t.Leg = 0x5A4A98; t.Edge = 0x24185A; break;
            }
            switch (lv.Look)
            {
                case Look.Morning: t.SkyTop = 0x4C97E0; t.SkyMid = 0xFFD9B4; t.SkyLow = 0xFFE9C4; t.Fog = 0xFFE2BC; t.SunLight = 0xFFE4BC; t.Ambient = 0xB4B4E0; t.Cast = 0xFFE9DA; t.SunPitch = 32; t.SkySun = 12; t.Haze = .12f; break;
                case Look.Sunset: t.SkyTop = 0x55409E; t.SkyMid = 0xF2806A; t.SkyLow = 0xFFC868; t.Fog = 0xF9AE7C; t.Sun = 0xFFE08A; t.SunLight = 0xFFC48C; t.Ambient = 0xAA8EC8; t.Cast = 0xE09A94; t.SunPitch = 26; t.SkySun = 8; t.Haze = .15f; break;
                case Look.Night: t.SkyTop = 0x0A1240; t.SkyMid = 0x263A86; t.SkyLow = 0x5C62B4; t.Fog = 0x34418A; t.Sun = 0xF4F6FF; t.SunLight = 0xA4B6F4; t.Ambient = 0x6274C8; t.Cast = 0x5664AC; t.Stars = t.Flies = t.Lines = true; t.SkySun = 21; t.FogStart = 35; t.FogEnd = 160; break;
                case Look.Mist: t.SkyTop = 0x8FBEC8; t.SkyMid = 0xCDE4DC; t.SkyLow = 0xEFF6E4; t.Fog = 0xDDECE0; t.SunLight = 0xF8F2D8; t.Ambient = 0xB4CCD0; t.Cast = 0xCFE0DC; t.Haze = .55f; t.FogStart = 16; t.FogEnd = 95; t.SkySun = 14; break;
                case Look.Storm: t.SkyTop = 0x33465F; t.SkyMid = 0x63798C; t.SkyLow = 0x9DB0B4; t.Fog = 0x84979F; t.Sun = 0xC8D4D8; t.SunLight = 0xC4D0DC; t.Ambient = 0x8AA0BC; t.Cast = 0x7C8C9E; t.Haze = .3f; t.FogStart = 24; t.FogEnd = 130; t.Rain = true; break;
                case Look.Cave: t.SkyTop = 0x1C1440; t.SkyMid = 0x4A3A80; t.SkyLow = 0x8A6AB0; t.Fog = 0x2C2050; t.SunLight = 0xD8C4F0; t.Ambient = 0x8C7CC8; t.Cast = 0x6A5CA8; t.Lines = t.Flies = t.Stars = true; t.FogStart = 14; t.FogEnd = 88; break;
            }
            return Made[key] = t;
        }

        public static readonly Theme[] All =
        {
            new Theme { Name = "Goldgrass Plains", BossName = "Rumble the Rhino", Story = "The great lantern on the mountain has gone out. Carry the spark home.",
                SkyTop = 0x1F7FD6, SkyMid = 0x7CCBF4, SkyLow = 0xFFF0D2, Fog = 0xF8E4BC, Sun = 0xFFFBE2, SunLight = 0xFFEFCB, Ambient = 0x9DB6E0,
                Track = 0xEBB06A, Track2 = 0xDF9F58, Side = 0x8F5230, Border = 0x0F8478, TriA = 0xFFC421, TriB = 0xE03A2E, Curb = 0xF7C87C, Ramp = 0xFFC421, Ground = 0xE3BC4E, Ground2 = 0x9DB542, FogStart = 50, FogEnd = 200, SunPitch = 44 },
            new Theme { Name = "Coral Bay", BossName = "Harbour Rush", Story = "The spark rides the sea wind past the old harbour.",
                SkyTop = 0x1F86D8, SkyMid = 0x63BDF0, SkyLow = 0xDDF5FF, Fog = 0xBFEAF6, Sun = 0xFFFBE0, SunLight = 0xFFFDF2, Ambient = 0x9CC0D8,
                BandA = 0xF0593E, BandB = 0x1597AC, Leg = 0xC79A68, Edge = 0x7A5A34, Track = 0xF7E0B2, Track2 = 0xEFD29C, Side = 0xB98450, Border = 0x12A5B5, TriA = 0xFFC421, TriB = 0xF0593E, Curb = 0xFFF3DC, Ramp = 0xFF8A5C, Ground = 0x22B9CC, Ground2 = 0x1AA3BE, FogEnd = 220 },
            new Theme { Name = "Drumbeat Market", BossName = "Cart Chaos", Story = "Drums call from the market. Mind the carts.",
                SkyTop = 0x3C8FD0, SkyMid = 0x9FD3EC, SkyLow = 0xFFE4B0, Fog = 0xFFDDA4, Sun = 0xFFF3C0, SunLight = 0xFFEFCF, Ambient = 0xB99AA6,
                Deck = Surf.Cloth, BandA = 0xFFC421, BandB = 0x7A3CC8, Gem = 0xFFF6E0, Edge = 0x6A1030, Track = 0xE8506A, Track2 = 0xDF445F, Side = 0x9C5A34, Border = 0x1F9A50, TriA = 0xFFF6E0, TriB = 0xFFC421, Curb = 0xF7D9A0, Ramp = 0xFF9A2E, Ground = 0xD9A066, Ground2 = 0xC68B50 },
            new Theme { Name = "Lantern City", BossName = "The Night Matatu", Story = "Night falls over the city, and the spark shines brighter.",
                SkyTop = 0x150A3A, SkyMid = 0x4A1F78, SkyLow = 0xB0408E, Fog = 0x542880, Sun = 0xFFF2D0, SunLight = 0xD8D0FF, Ambient = 0x8468C0,
                Deck = Surf.Metal, Rail = Surf.Metal, BandA = 0x25D0C8, BandB = 0xEF3E96, Leg = 0x4A3AA8, Edge = 0x24105A, Track = 0x6A44E0, Track2 = 0x5E38D2, Side = 0x35188A, Border = 0xEF3E96, TriA = 0x25D0C8, TriB = 0xFFC421, Curb = 0x28D6D0, Ramp = 0xFF5FA8, Ground = 0x2A1758, Ground2 = 0x33206A, FogStart = 35, FogEnd = 170, SunYaw = 30 },
            new Theme { Name = "Frostpeak", BossName = "The Giant Snowball", Story = "One last climb. The lantern is waiting above the clouds.",
                SkyTop = 0x3F78CC, SkyMid = 0xA6CDF2, SkyLow = 0xFFE6E4, Fog = 0xE2EAFA, Sun = 0xFFF6EA, SunLight = 0xFFF4EE, Ambient = 0xA8B6E0,
                Rail = Surf.Paint, BandA = 0xE8404A, BandB = 0x2C6FD0, Gem = 0xFFFFFF, Leg = 0x8A6A58, Edge = 0x4A5C88, Track = 0xD8C3AE, Track2 = 0xCDB49C, Side = 0x5C93C8, Border = 0x2C6FD0, TriA = 0xFFFFFF, TriB = 0xF0484E, Curb = 0xFFFFFF, Ramp = 0x7BC6F0, Ground = 0xF1F6FF, Ground2 = 0xDCE7FA },
        };
    }
}
