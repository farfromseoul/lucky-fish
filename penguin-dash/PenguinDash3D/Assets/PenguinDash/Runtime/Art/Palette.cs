using UnityEngine;

namespace PenguinDash.Art
{
    /// <summary>구역별 하늘·빙판·오로라 색 (GDD §6 테마). 원작 없는 자체 팔레트입니다.</summary>
    public struct ZoneTheme
    {
        public Color SkyTop, SkyMid, SkyHorizon, Fog, Ice, Snow, AuroraA, AuroraB, Sun;
        public float AuroraStrength, StarStrength, SunIntensity;

        public static ZoneTheme Lerp(ZoneTheme a, ZoneTheme b, float t)
        {
            return new ZoneTheme
            {
                SkyTop = Color.Lerp(a.SkyTop, b.SkyTop, t),
                SkyMid = Color.Lerp(a.SkyMid, b.SkyMid, t),
                SkyHorizon = Color.Lerp(a.SkyHorizon, b.SkyHorizon, t),
                Fog = Color.Lerp(a.Fog, b.Fog, t),
                Ice = Color.Lerp(a.Ice, b.Ice, t),
                Snow = Color.Lerp(a.Snow, b.Snow, t),
                AuroraA = Color.Lerp(a.AuroraA, b.AuroraA, t),
                AuroraB = Color.Lerp(a.AuroraB, b.AuroraB, t),
                Sun = Color.Lerp(a.Sun, b.Sun, t),
                AuroraStrength = Mathf.Lerp(a.AuroraStrength, b.AuroraStrength, t),
                StarStrength = Mathf.Lerp(a.StarStrength, b.StarStrength, t),
                SunIntensity = Mathf.Lerp(a.SunIntensity, b.SunIntensity, t),
            };
        }
    }

    public static class Palette
    {
        static Color H(string s) => Mats.Hex(s);

        public static readonly ZoneTheme[] Zones =
        {
            // Zone 1 백야 빙원: 맑은 파스텔 하늘 + 옅은 오로라
            new ZoneTheme { SkyTop = H("#6FA8FF"), SkyMid = H("#A9D3FF"), SkyHorizon = H("#FFE3F1"), Fog = H("#E8F1FF"),
                Ice = H("#CFEFFF"), Snow = H("#FFFFFF"), AuroraA = H("#7CFFCB"), AuroraB = H("#B892FF"), Sun = H("#FFF1DA"),
                AuroraStrength = 0.35f, StarStrength = 0f, SunIntensity = 1.15f },
            // Zone 2 오로라 협곡: 짙은 남색 밤 + 에메랄드 오로라
            new ZoneTheme { SkyTop = H("#0B1240"), SkyMid = H("#1F2D7A"), SkyHorizon = H("#5E7BD6"), Fog = H("#3B4E9C"),
                Ice = H("#9ED8FF"), Snow = H("#DDE8FF"), AuroraA = H("#3DFFB0"), AuroraB = H("#4FD8FF"), Sun = H("#B9CCFF"),
                AuroraStrength = 1f, StarStrength = 1f, SunIntensity = 0.75f },
            // Zone 3 심야 빙산: 보라·청록
            new ZoneTheme { SkyTop = H("#160B3A"), SkyMid = H("#43207A"), SkyHorizon = H("#2FB3B8"), Fog = H("#4A3A8C"),
                Ice = H("#A6F3EE"), Snow = H("#E4E0FF"), AuroraA = H("#B46BFF"), AuroraB = H("#3DF2D9"), Sun = H("#D6C8FF"),
                AuroraStrength = 0.9f, StarStrength = 0.8f, SunIntensity = 0.7f },
            // Zone 4 수정 동굴: 네온 시안 + 어두운 배경
            new ZoneTheme { SkyTop = H("#050A1A"), SkyMid = H("#0C2A44"), SkyHorizon = H("#14C8E6"), Fog = H("#0E3550"),
                Ice = H("#7FF6FF"), Snow = H("#BFEFFF"), AuroraA = H("#2CF6FF"), AuroraB = H("#FF6BE0"), Sun = H("#A8F4FF"),
                AuroraStrength = 0.8f, StarStrength = 0.4f, SunIntensity = 0.65f },
            // Zone 5 남극점 기지: 황금 노을
            new ZoneTheme { SkyTop = H("#3A2A7A"), SkyMid = H("#FF8A7A"), SkyHorizon = H("#FFD27A"), Fog = H("#FFC59A"),
                Ice = H("#FFE9D6"), Snow = H("#FFF6EE"), AuroraA = H("#FFB36B"), AuroraB = H("#FF6B9E"), Sun = H("#FFD9A0"),
                AuroraStrength = 0.45f, StarStrength = 0.2f, SunIntensity = 1.1f },
        };

        // 캐릭터·오브젝트
        public static readonly Color PenguinBody = H("#1E2440");
        public static readonly Color PenguinBelly = H("#FFFFFF");
        public static readonly Color Beak = H("#FFA233");
        public static readonly Color Scarf = H("#FF3B5C");
        public static readonly Color Cheek = H("#FF9EB5");

        /// <summary>사탕색 생선 젤리 4종.</summary>
        public static readonly Color[] Candy = { H("#FF5FA2"), H("#4FE3C1"), H("#FFD23F"), H("#6FA8FF") };
        public static readonly Color Gold = H("#FFC83D");
        public static readonly Color ArchIce = H("#BDF4FF");
        public static readonly Color HoleWater = H("#0E3B73");
        public static readonly Color HoleRim = H("#E9FBFF");
    }
}
