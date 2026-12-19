using System;

namespace DeepCast.Core
{
    public enum NetGrade { Miss, Normal, Good, Perfect }

    /// <summary>걸린 물고기 한 마리 (챔질 순간 크기가 정해지고, 물 밖으로 나와야 정체가 공개됩니다).</summary>
    public struct HookedFish
    {
        public int SpeciesIndex;
        public double LengthCm;
        public double WeightKg;
        public double TopPercent;  // 상위 몇 % (0..1, 작을수록 대물)
        public double PowerScale;  // 같은 종 안에서의 힘 배율 (큰 놈일수록 셈)

        public Species Species => Catalog.AllSpecies[SpeciesIndex];

        public static HookedFish Roll(int speciesIndex, double bigFishMult, ref Rng rng)
        {
            var sp = Catalog.AllSpecies[speciesIndex];
            // "대물 확률 ×m": 상위 비율을 1/m로 압축 → 상위 x% 이상이 나올 확률이 정확히 m배 (x ≤ 1/m 구간)
            double top = rng.NextDouble() / Math.Max(1.0, bigFishMult);
            if (top < 1e-4) top = 1e-4;
            double q = 1 - top;
            double len = sp.LenMin + (sp.LenMax - sp.LenMin) * Math.Pow(q, 1.6);
            if (top < 0.003) len = sp.LenMax * (1 + (0.003 - top) / 0.003 * 0.12); // 전설급 괴물
            len *= rng.Range(0.985, 1.015);
            double w = sp.WeightKg(len) * rng.Range(0.92, 1.08);
            double typical = sp.TypicalKg;
            return new HookedFish
            {
                SpeciesIndex = speciesIndex, LengthCm = Math.Round(len, 1), WeightKg = Math.Round(w, 2), TopPercent = top,
                PowerScale = MathX.Clamp(Math.Pow(w / Math.Max(0.05, typical), 0.35), 0.6, 1.8),
            };
        }

        /// <summary>히트 컷 크기 추정 표시 (예: "추정 60~70cm · 3kg+"). 실제 크기를 10cm 단위로 뭉갭니다.</summary>
        public void Estimate(out int lenLo, out int lenHi, out double kgFloor)
        {
            lenLo = (int)(LengthCm / 10) * 10;
            lenHi = lenLo + 10;
            kgFloor = WeightKg >= 1 ? Math.Floor(WeightKg) : Math.Floor(WeightKg * 10) / 10;
        }
    }

    /// <summary>잡은 결과 (정체 공개·정산·도감용)</summary>
    public struct CatchRecord
    {
        public int SpeciesIndex;
        public double LengthCm, WeightKg, TopPercent;
        public NetGrade Net;
        public bool Half;          // 상어에게 반쪽 뜯김
        public bool GuessedRight;
        public int Combo;
        public int Gold;           // 판매가 (정산 전 기본)
        public int BonusGold;      // 정체 추리·스릴 보너스

        public Species Species => Catalog.AllSpecies[SpeciesIndex];

        /// <summary>어탁 품질 ★ (랜딩 등급에 따라 차등, DC-09)</summary>
        public int Stars => Half ? 1 : (Net == NetGrade.Perfect ? 3 : (Net == NetGrade.Good ? 2 : 1));

        public bool IsTrophy => TopPercent <= 0.10 && !Half;

        public int TopPercentDisplay => Math.Max(1, (int)Math.Ceiling(TopPercent * 100));
    }

    public static class Pricing
    {
        public static int Value(Species sp, double weightKg, NetGrade net, bool half, int combo, double spotBonus, Config c)
        {
            double v = weightKg * sp.PricePerKg;
            if (net == NetGrade.Perfect) v *= 1 + c.NetPerfectPriceBonus;
            if (half) v *= 0.3;
            v *= 1 + combo * c.ComboGoldStep;
            v *= spotBonus;
            return Math.Max(5, (int)Math.Round(v / 5.0) * 5);
        }
    }
}
