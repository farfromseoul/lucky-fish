using System.Collections.Generic;

namespace DeepCast.Core
{
    /// <summary>낚시터 한 곳의 출현 어종 항목</summary>
    public struct SpotFish
    {
        public string SpeciesId;
        public double Weight; // 상대 출현 가중치
        public SpotFish(string id, double w) { SpeciesId = id; Weight = w; }
    }

    public sealed class Spot
    {
        public string Id;
        public string Name;
        public string Region;
        public string Kind;        // "강 · 민물" 같은 표시용
        public Water Water;
        public double DepthMin, DepthMax;
        public string Bottom;      // 바닥 지형 표기 (DC-04)
        public TimeOfDay Time;     // 이 낚시터의 기본 시간대
        public double NightGoldBonus = 1.0; // 한강 야경 보너스 ×1.2
        public double SharkChance;          // 파이트당 상어 난입 확률 (DC-08)
        public int BoatLevel = 1, FinderLevel = 1; // 해금 조건
        public bool Ready = true;  // false = 지도에만 보이는 "준비 중" 낚시터
        public string Feature;     // 한 줄 특징
        public string Bait;        // 미끼 표시 (민물: 지렁이, 바다: 크릴)
        public double MapX, MapY;  // 지도 좌표 0..1 (왼쪽 위 원점) = 경도 124.8~130.0°, 위도 38.8~33.0° 선형 투영
        public SpotFish[] Fish;
        public string[] PreviewNames = new string[0]; // 준비 중 낚시터의 예정 어종
    }

    /// <summary>
    /// 어종·낚시터 데이터 테이블 (DC-10). 이슈는 "ScriptableObject 등"으로 분리하라고 했는데,
    /// 순수 C# 표로 두면 Unity 없이 테스트로 확률표를 검증할 수 있어 이쪽을 택했습니다.
    /// 나중에 기획자가 에디터에서 고치려면 같은 필드를 가진 ScriptableObject를 만들어 여기로 읽어 오면 됩니다.
    ///
    /// 서식 근거(2026-12-19 조회): 서울시 한강 어류 조사(누치·강준치·끄리 우점, 메기·뱀장어·황쏘가리 확인),
    /// 팔당호 조사(배스·블루길 우점, 강준치·누치·쏘가리, 뱀장어 기록). 출현 가중치는 게임용 값입니다.
    /// </summary>
    public static class Catalog
    {
        public static readonly Species[] AllSpecies =
        {
            // ── 민물 ─────────────────────────────
            new Species { Id = "carp", Name = "잉어", Hanja = "鯉", Latin = "Cyprinus carpio", Water = Water.Fresh, Rarity = Rarity.Common, Shape = BodyShape.Carp,
                LenMin = 35, LenMax = 90, WeightK = 15, DepthMin = 1, DepthMax = 8, DuskW = 1.2, NightW = 1.1,
                NibbleMin = 2, NibbleMax = 4, NibbleGap = 1.4, MainWindow = 0.9, Wariness = 0.35,
                Power = 0.72, Stamina = 0.85, DashRate = 0.22, Speed = 2.2, PricePerKg = 300,
                Desc = "강과 호수의 터줏대감. 힘이 세고 오래 버텨 '민물의 황제'라 불려요.", Hint = "바닥 가까이, 낮에도 잘 물어요" },
            new Species { Id = "crucian", Name = "붕어", Hanja = "鮒", Latin = "Carassius auratus", Water = Water.Fresh, Rarity = Rarity.Common, Shape = BodyShape.Crucian,
                LenMin = 15, LenMax = 42, WeightK = 18, DepthMin = 1, DepthMax = 6,
                NibbleMin = 2, NibbleMax = 5, NibbleGap = 1.1, MainWindow = 0.65, Wariness = 0.3,
                Power = 0.32, Stamina = 0.5, DashRate = 0.15, Speed = 1.4, PricePerKg = 500,
                Desc = "찌올림 손맛의 대명사. 30.3cm를 넘으면 '월척'이에요.", Hint = "예신이 여러 번 오는 얌전한 입질" },
            new Species { Id = "skygazer", Name = "누치", Hanja = "", Latin = "Hemibarbus labeo", Water = Water.Fresh, Rarity = Rarity.Common, Shape = BodyShape.Torpedo, Schooling = true,
                LenMin = 25, LenMax = 60, WeightK = 10, DepthMin = 1, DepthMax = 6,
                NibbleMin = 1, NibbleMax = 3, NibbleGap = 1.0, MainWindow = 0.7, Wariness = 0.25,
                Power = 0.52, Stamina = 0.6, DashRate = 0.35, Speed = 2.4, PricePerKg = 120,
                Desc = "한강 조사에서 가장 많이 잡히는 큰 잉어과. 모래 바닥을 떼 지어 훑어요.", Hint = "모래 바닥의 떼 반응" },
            new Species { Id = "redfin", Name = "강준치", Hanja = "", Latin = "Chanodichthys erythropterus", Water = Water.Fresh, Rarity = Rarity.Common, Shape = BodyShape.Torpedo,
                LenMin = 40, LenMax = 95, WeightK = 6.5, DepthMin = 0.5, DepthMax = 5, DuskW = 1.6,
                NibbleMin = 0, NibbleMax = 1, NibbleGap = 0.6, MainWindow = 0.5, Wariness = 0.3,
                Power = 0.58, Stamina = 0.45, DashRate = 0.5, JumpRate = 0.12, Speed = 3.2, PricePerKg = 80,
                Desc = "은빛 긴 몸의 육식어. 해질녘 수면에서 먹이를 쫓다 바늘털이를 해요.", Hint = "해질녘 수면 가까이" },
            new Species { Id = "bass", Name = "배스", Hanja = "", Latin = "Micropterus salmoides", Water = Water.Fresh, Rarity = Rarity.Common, Shape = BodyShape.Bass,
                LenMin = 25, LenMax = 58, WeightK = 14, DepthMin = 1, DepthMax = 8, DuskW = 1.4,
                NibbleMin = 0, NibbleMax = 2, NibbleGap = 0.7, MainWindow = 0.6, Wariness = 0.2,
                Power = 0.58, Stamina = 0.55, DashRate = 0.4, JumpRate = 0.18, Speed = 2.6, PricePerKg = 150,
                Desc = "북미에서 들어온 외래 육식어. 생태계 교란종이라 잡으면 오히려 도움이 돼요.", Hint = "입질이 시원하고 잘 뛰어요" },
            new Species { Id = "bluegill", Name = "블루길", Hanja = "", Latin = "Lepomis macrochirus", Water = Water.Fresh, Rarity = Rarity.Common, Shape = BodyShape.Sunfish, Schooling = true,
                LenMin = 10, LenMax = 24, WeightK = 22, DepthMin = 0.5, DepthMax = 5,
                NibbleMin = 2, NibbleMax = 5, NibbleGap = 0.7, MainWindow = 0.5, Wariness = 0.1,
                Power = 0.22, Stamina = 0.3, DashRate = 0.3, Speed = 1.6, PricePerKg = 200,
                Desc = "파란 아가미 덮개의 외래어. 떼로 몰려와 미끼를 콕콕 쪼아요.", Hint = "얕은 곳의 작은 떼" },
            new Species { Id = "catfish", Name = "메기", Hanja = "鯰", Latin = "Silurus asotus", Water = Water.Fresh, Rarity = Rarity.Uncommon, Shape = BodyShape.Catfish,
                LenMin = 40, LenMax = 100, WeightK = 7, DepthMin = 2, DepthMax = 10, DayW = 0.25, DuskW = 0.8, NightW = 2.6,
                NibbleMin = 1, NibbleMax = 2, NibbleGap = 1.6, MainWindow = 1.1, Wariness = 0.35,
                Power = 0.78, Stamina = 0.7, DashRate = 0.3, Speed = 2.0, PricePerKg = 250,
                Desc = "밤의 사냥꾼. 긴 수염으로 바닥을 더듬으며 밤에 활발해져요.", Hint = "밤에만 잘 나오는 종" },
            new Species { Id = "mandarin", Name = "쏘가리", Hanja = "鱖", Latin = "Siniperca scherzeri", Water = Water.Fresh, Rarity = Rarity.Rare, Shape = BodyShape.Perch,
                LenMin = 22, LenMax = 50, WeightK = 13, DepthMin = 2, DepthMax = 12, DuskW = 1.3, NightW = 1.5,
                NibbleMin = 0, NibbleMax = 1, NibbleGap = 0.6, MainWindow = 0.45, Wariness = 0.55,
                Power = 0.66, Stamina = 0.55, DashRate = 0.45, JumpRate = 0.05, Speed = 2.6, PricePerKg = 1500,
                Desc = "표범 무늬의 '민물고기의 왕'. 바위 틈에 숨었다가 지나가는 먹이를 덮쳐요.", Hint = "바위가 많은 깊은 곳의 희귀 반응" },
            new Species { Id = "kkeuri", Name = "끄리", Hanja = "", Latin = "Opsariichthys uncirostris", Water = Water.Fresh, Rarity = Rarity.Common, Shape = BodyShape.Torpedo, Schooling = true,
                LenMin = 20, LenMax = 38, WeightK = 9, DepthMin = 0.5, DepthMax = 4,
                NibbleMin = 0, NibbleMax = 2, NibbleGap = 0.5, MainWindow = 0.45, Wariness = 0.2,
                Power = 0.4, Stamina = 0.35, DashRate = 0.5, JumpRate = 0.1, Speed = 3.0, PricePerKg = 100,
                Desc = "입이 ㄱ자로 휜 날쌘 육식어. 떼로 수면을 휘저어요.", Hint = "수면 가까이 빠른 떼" },
            new Species { Id = "eel", Name = "뱀장어", Hanja = "鰻", Latin = "Anguilla japonica", Water = Water.Fresh, Rarity = Rarity.Rare, Shape = BodyShape.Eel,
                LenMin = 45, LenMax = 90, WeightK = 2.2, DepthMin = 3, DepthMax = 12, DayW = 0.2, DuskW = 0.6, NightW = 3,
                NibbleMin = 2, NibbleMax = 4, NibbleGap = 1.8, MainWindow = 1.2, Wariness = 0.5,
                Power = 0.7, Stamina = 0.85, DashRate = 0.2, Speed = 1.8, PricePerKg = 3000,
                Desc = "먼 바다에서 태어나 강을 거슬러 온 장어. 밤에 바닥을 누벼요.", Hint = "밤, 깊은 바닥" },
            new Species { Id = "kkeokji", Name = "꺽지", Hanja = "", Latin = "Coreoperca herzi", Water = Water.Fresh, Rarity = Rarity.Uncommon, Shape = BodyShape.Perch,
                LenMin = 10, LenMax = 22, WeightK = 16, DepthMin = 1, DepthMax = 8,
                NibbleMin = 0, NibbleMax = 2, NibbleGap = 0.6, MainWindow = 0.45, Wariness = 0.3,
                Power = 0.34, Stamina = 0.4, DashRate = 0.35, Speed = 1.8, PricePerKg = 600,
                Desc = "한국 고유종. 바위 틈을 지키는 작은 사냥꾼이에요.", Hint = "바위 지형의 작은 반응" },

            // ── 바다 (서해) ───────────────────────
            new Species { Id = "rockfish", Name = "우럭", Hanja = "", Latin = "Sebastes schlegelii", Water = Water.Salt, Rarity = Rarity.Common, Shape = BodyShape.Rockfish,
                LenMin = 20, LenMax = 50, WeightK = 17, DepthMin = 8, DepthMax = 30, NightW = 1.3,
                NibbleMin = 1, NibbleMax = 3, NibbleGap = 0.9, MainWindow = 0.8, Wariness = 0.25,
                Power = 0.55, Stamina = 0.5, DashRate = 0.25, Speed = 1.6, PricePerKg = 900,
                Desc = "정식 이름은 조피볼락. 서해 암초 바닥의 대표 어종이에요.", Hint = "암초 바닥 가까이" },
            new Species { Id = "flounder", Name = "광어", Hanja = "鮃", Latin = "Paralichthys olivaceus", Water = Water.Salt, Rarity = Rarity.Uncommon, Shape = BodyShape.Flatfish,
                LenMin = 35, LenMax = 80, WeightK = 10, DepthMin = 5, DepthMax = 30,
                NibbleMin = 1, NibbleMax = 3, NibbleGap = 1.2, MainWindow = 0.9, Wariness = 0.4,
                Power = 0.64, Stamina = 0.6, DashRate = 0.3, Speed = 1.8, PricePerKg = 1200,
                Desc = "정식 이름은 넙치. 모래에 납작 숨었다가 솟구쳐 먹이를 낚아채요. 두 눈이 왼쪽에 있어요.", Hint = "모래 바닥의 큰 반응" },
            new Species { Id = "greenling", Name = "노래미", Hanja = "", Latin = "Hexagrammos otakii", Water = Water.Salt, Rarity = Rarity.Common, Shape = BodyShape.Rockfish,
                LenMin = 20, LenMax = 45, WeightK = 12, DepthMin = 3, DepthMax = 20,
                NibbleMin = 1, NibbleMax = 3, NibbleGap = 0.9, MainWindow = 0.7, Wariness = 0.25,
                Power = 0.44, Stamina = 0.45, DashRate = 0.3, Speed = 1.7, PricePerKg = 700,
                Desc = "정식 이름은 쥐노래미. 해초 숲과 바위 사이에 살아요.", Hint = "해초·바위 사이" },
            new Species { Id = "goby", Name = "망둥어", Hanja = "", Latin = "Acanthogobius flavimanus", Water = Water.Salt, Rarity = Rarity.Common, Shape = BodyShape.Goby, Schooling = true,
                LenMin = 12, LenMax = 28, WeightK = 9, DepthMin = 0.5, DepthMax = 6,
                NibbleMin = 1, NibbleMax = 4, NibbleGap = 0.6, MainWindow = 0.55, Wariness = 0.05,
                Power = 0.2, Stamina = 0.25, DashRate = 0.2, Speed = 1.2, PricePerKg = 300,
                Desc = "정식 이름은 문절망둑. 서해 갯벌의 단골손님이에요.", Hint = "얕은 곳, 아무거나 잘 물어요" },
            new Species { Id = "seabass", Name = "농어", Hanja = "鱸", Latin = "Lateolabrax japonicus", Water = Water.Salt, Rarity = Rarity.Uncommon, Shape = BodyShape.Bass,
                LenMin = 40, LenMax = 95, WeightK = 9.5, DepthMin = 1, DepthMax = 12, DuskW = 1.6, NightW = 1.2,
                NibbleMin = 0, NibbleMax = 1, NibbleGap = 0.5, MainWindow = 0.5, Wariness = 0.4,
                Power = 0.74, Stamina = 0.6, DashRate = 0.5, JumpRate = 0.2, Speed = 3.2, PricePerKg = 1300,
                Desc = "바늘털이의 제왕. 물 위로 솟구쳐 머리를 흔들어 바늘을 털어 내요.", Hint = "해질녘 물살이 센 곳" },
        };

        public static readonly Spot[] Spots =
        {
            new Spot { Id = "hangang", Name = "한강 · 반포", Region = "서울", Kind = "강 · 민물", Water = Water.Fresh,
                DepthMin = 3, DepthMax = 8, Bottom = "모래+진흙", Time = TimeOfDay.Night, NightGoldBonus = 1.2,
                Feature = "도심 야경 밤낚시 · 메기·뱀장어 ↑ · 야경 보너스 ×1.2", Bait = "지렁이", MapX = 0.421, MapY = 0.222,
                Fish = new[] { F("carp", 28), F("crucian", 18), F("skygazer", 26), F("redfin", 18), F("bass", 8), F("catfish", 10), F("kkeuri", 8), F("eel", 3), F("mandarin", 1.5) } },
            new Spot { Id = "paldang", Name = "팔당호", Region = "경기 남양주·하남", Kind = "호수 · 민물", Water = Water.Fresh,
                DepthMin = 4, DepthMax = 15, Bottom = "진흙+바위", Time = TimeOfDay.Dusk,
                Feature = "수도권 대표 호수 · 배스·블루길 천국", Bait = "지렁이", MapX = 0.477, MapY = 0.219,
                Fish = new[] { F("bluegill", 26), F("bass", 24), F("crucian", 14), F("carp", 10), F("redfin", 12), F("skygazer", 8), F("kkeuri", 6), F("catfish", 6), F("mandarin", 3), F("eel", 1.5) } },
            new Spot { Id = "uiam", Name = "의암호 (춘천)", Region = "강원 춘천", Kind = "호수 · 민물", Water = Water.Fresh,
                DepthMin = 5, DepthMax = 18, Bottom = "바위+자갈", Time = TimeOfDay.Dusk, FinderLevel = 2,
                Feature = "맑은 계류 · 쏘가리·꺽지의 바위 지형", Bait = "지렁이", MapX = 0.554, MapY = 0.162,
                Fish = new[] { F("mandarin", 8), F("kkeokji", 16), F("crucian", 14), F("carp", 12), F("skygazer", 16), F("bass", 14), F("kkeuri", 10), F("redfin", 6), F("catfish", 4) } },
            new Spot { Id = "yeongheung", Name = "인천 영흥도", Region = "인천 옹진", Kind = "바다 · 서해", Water = Water.Salt,
                DepthMin = 6, DepthMax = 30, Bottom = "모래+암초", Time = TimeOfDay.Dusk, BoatLevel = 2, SharkChance = 0.05,
                Feature = "서해 선상 · 우럭·광어 · 해질녘 농어", Bait = "크릴", MapX = 0.321, MapY = 0.266,
                Fish = new[] { F("rockfish", 28), F("greenling", 20), F("goby", 24), F("flounder", 14), F("seabass", 9) } },
            new Spot { Id = "inje", Name = "인제 빙어호", Region = "강원 인제", Kind = "호수 · 겨울 한정", Water = Water.Fresh, Ready = false,
                Feature = "얼음낚시 · 빙어 줄낚시 미니게임", MapX = 0.648, MapY = 0.126, PreviewNames = new[] { "빙어", "무지개송어" }, Fish = new SpotFish[0] },
            new Spot { Id = "gangneung", Name = "강릉", Region = "강원 강릉", Kind = "바다 · 동해", Water = Water.Salt, Ready = false,
                Feature = "맑은 동해 · 겨울 방어", MapX = 0.788, MapY = 0.181, PreviewNames = new[] { "가자미", "고등어", "황어", "방어" }, Fish = new SpotFish[0] },
            new Spot { Id = "tongyeong", Name = "통영", Region = "경남 통영", Kind = "바다 · 남해", Water = Water.Salt, Ready = false,
                Feature = "돔 3종 서식", MapX = 0.698, MapY = 0.681, PreviewNames = new[] { "참돔", "감성돔", "돌돔", "볼락" }, Fish = new SpotFish[0] },
            new Spot { Id = "jeju", Name = "제주", Region = "제주", Kind = "바다 · 외해", Water = Water.Salt, Ready = false,
                Feature = "대물·희귀 · 전설의 다금바리", MapX = 0.337, MapY = 0.934, PreviewNames = new[] { "벵에돔", "부시리", "옥돔", "자바리" }, Fish = new SpotFish[0] },
        };

        private static SpotFish F(string id, double w) => new SpotFish(id, w);

        private static Dictionary<string, Species> _byId;

        public static Species Get(string id)
        {
            if (_byId == null)
            {
                var d = new Dictionary<string, Species>();
                foreach (var s in AllSpecies) d[s.Id] = s;
                _byId = d;
            }
            return _byId.TryGetValue(id, out var sp) ? sp : null;
        }

        public static int IndexOf(Species s)
        {
            for (int i = 0; i < AllSpecies.Length; i++) if (AllSpecies[i] == s) return i;
            return -1;
        }

        public static Spot GetSpot(string id)
        {
            foreach (var s in Spots) if (s.Id == id) return s;
            return null;
        }

        /// <summary>도감 번호 (1부터)</summary>
        public static int DexNo(Species s) => IndexOf(s) + 1;

        public static int DexTotal => AllSpecies.Length;

        /// <summary>달(1~12) → 계절</summary>
        public static Season SeasonOf(int month)
        {
            if (month >= 3 && month <= 5) return Season.Spring;
            if (month >= 6 && month <= 8) return Season.Summer;
            if (month >= 9 && month <= 11) return Season.Autumn;
            return Season.Winter;
        }
    }
}
