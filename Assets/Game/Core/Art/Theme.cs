namespace BallGame.Core
{
    /// <summary>Colours of one world.</summary>
    public sealed class Theme
    {
        public string Name = "", BossName = "", Story = "";
        public int SkyTop, SkyMid, SkyLow, Fog, Sun, SunLight, Ambient;
        public int Track, Track2, Side, Border, TriA, TriB, Curb, Ramp;
        public int Ground, Ground2;
        public float FogStart = 45, FogEnd = 190;
        public float SunYaw = -35, SunPitch = 48;

        public static readonly Theme[] All =
        {
            new Theme { Name = "Goldgrass Plains", BossName = "Rumble the Rhino", Story = "The great lantern on the mountain has gone out. Carry the spark home.",
                SkyTop = 0x1F7FD6, SkyMid = 0x7CCBF4, SkyLow = 0xFFF0D2, Fog = 0xF8E4BC, Sun = 0xFFFBE2, SunLight = 0xFFEFCB, Ambient = 0x9DB6E0,
                Track = 0xEBB06A, Track2 = 0xDF9F58, Side = 0x8F5230, Border = 0x0F8478, TriA = 0xFFC421, TriB = 0xE03A2E, Curb = 0xF7C87C, Ramp = 0xFFC421, Ground = 0xE3BC4E, Ground2 = 0x9DB542, FogStart = 50, FogEnd = 200, SunPitch = 44 },
            new Theme { Name = "Coral Bay", BossName = "Harbour Rush", Story = "The spark rides the sea wind past the old harbour.",
                SkyTop = 0x1F86D8, SkyMid = 0x63BDF0, SkyLow = 0xDDF5FF, Fog = 0xBFEAF6, Sun = 0xFFFBE0, SunLight = 0xFFFDF2, Ambient = 0x9CC0D8,
                Track = 0xFBEFCB, Track2 = 0xF4E5B8, Side = 0xC98A4A, Border = 0x12A5B5, TriA = 0xFFC421, TriB = 0xF0593E, Curb = 0xFFC93C, Ramp = 0xFF8A5C, Ground = 0x22B9CC, Ground2 = 0x1AA3BE, FogEnd = 220 },
            new Theme { Name = "Drumbeat Market", BossName = "Cart Chaos", Story = "Drums call from the market. Mind the carts.",
                SkyTop = 0x4FA3C9, SkyMid = 0xFFD98A, SkyLow = 0xFFEFC4, Fog = 0xFFE2A6, Sun = 0xFFF3C0, SunLight = 0xFFEFCF, Ambient = 0xB99AA6,
                Track = 0xF2667F, Track2 = 0xEA5873, Side = 0x9C2348, Border = 0x1F9A50, TriA = 0xFFF6E0, TriB = 0xFFC421, Curb = 0xFFF6E0, Ramp = 0x7A3CC8, Ground = 0xD9A066, Ground2 = 0xC68B50 },
            new Theme { Name = "Lantern City", BossName = "The Night Matatu", Story = "Night falls over the city, and the spark shines brighter.",
                SkyTop = 0x150A3A, SkyMid = 0x4A1F78, SkyLow = 0xB0408E, Fog = 0x542880, Sun = 0xFFF2D0, SunLight = 0xD8D0FF, Ambient = 0x8468C0,
                Track = 0x7448F2, Track2 = 0x693CE8, Side = 0x35188A, Border = 0xEF3E96, TriA = 0x25D0C8, TriB = 0xFFC421, Curb = 0x28D6D0, Ramp = 0xFF5FA8, Ground = 0x2A1758, Ground2 = 0x33206A, FogStart = 35, FogEnd = 170, SunYaw = 30 },
            new Theme { Name = "Frostpeak", BossName = "The Giant Snowball", Story = "One last climb. The lantern is waiting above the clouds.",
                SkyTop = 0x6E7FC8, SkyMid = 0xC3C6EE, SkyLow = 0xFFE3E6, Fog = 0xDCE4F8, Sun = 0xFFF6EA, SunLight = 0xFFF4EE, Ambient = 0xA8B6E0,
                Track = 0xBFE3F8, Track2 = 0xB0D9F3, Side = 0x5C93C8, Border = 0x2C6FD0, TriA = 0xFFFFFF, TriB = 0xF0484E, Curb = 0xFFFFFF, Ramp = 0x7BC6F0, Ground = 0xF1F6FF, Ground2 = 0xDCE7FA },
        };
    }
}
