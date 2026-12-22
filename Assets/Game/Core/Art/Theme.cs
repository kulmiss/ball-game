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
