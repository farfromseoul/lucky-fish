using System;

namespace DeepCast.Core
{
    public enum CastGrade { Normal, Good, Perfect }

    /// <summary>캐스팅 결과: 착수점(배 기준 x 좌우, z 앞)과 판정.</summary>
    public struct CastResult
    {
        public CastGrade Grade;
        public double X, Z;
        public double TimingError;  // 금색 존 중심과의 차(s), 탭 안 함 = NaN
        public bool HitHotspot;
        public int HotspotIndex;
        public double FlightTime;   // 비행 시간(s), 연출용
    }

    /// <summary>
    /// DC-03 캐스팅 (리듬 + 조준).
    /// 드래그로 방향·거리를 정하고 놓으면 링이 줄어듭니다. 링이 금색 존(<see cref="Config.RingPerfectAt"/>)에 겹칠 때 탭.
    /// 판정 창은 Config로 분리, 미끼 슬롯 버프(PERFECT +0.03초)는 <see cref="PerfectBonus"/>로 받습니다.
    /// </summary>
    public static class CastJudge
    {
        public static CastGrade Judge(double timingError, Config c, double perfectBonus = 0)
        {
            if (double.IsNaN(timingError)) return CastGrade.Normal;
            double e = Math.Abs(timingError);
            if (e <= c.PerfectWindow + perfectBonus) return CastGrade.Perfect;
            if (e <= c.GoodWindow + perfectBonus) return CastGrade.Good;
            return CastGrade.Normal;
        }

        /// <summary>링 크기 1 → 0 (t초 경과). 금색 존 크기는 <see cref="GoldRingSize"/>.</summary>
        public static double RingSize(double t, Config c) => MathX.Clamp01(1 - t / c.RingDuration);

        public static double GoldRingSize(Config c) => 1 - c.RingPerfectAt / c.RingDuration;

        /// <param name="aimAngle">라디안, 0 = 정면, + = 오른쪽</param>
        /// <param name="power">0..1 드래그 길이</param>
        /// <param name="tapTime">링 시작 후 탭한 시각(s). 탭하지 않았으면 NaN</param>
        public static CastResult Resolve(double aimAngle, double power, double tapTime, double windX, Config c,
            ref Rng rng, Hotspot[] hotspots, int hotspotCount, double perfectBonus = 0)
        {
            double err = double.IsNaN(tapTime) ? double.NaN : tapTime - c.RingPerfectAt;
            var grade = Judge(err, c, perfectBonus);
            double bonus = grade == CastGrade.Perfect ? c.PerfectDistanceBonus : (grade == CastGrade.Good ? c.GoodDistanceBonus : 0);
            double scatter = grade == CastGrade.Perfect ? c.ScatterPerfect : (grade == CastGrade.Good ? c.ScatterGood : c.ScatterNormal);

            double dist = MathX.Lerp(c.CastMinDistance, c.CastMaxDistance, MathX.Clamp01(power)) * (1 + bonus);
            double flight = 0.55 + dist * 0.022;
            double x = Math.Sin(aimAngle) * dist + rng.Gaussian() * scatter * 0.5 + windX * c.WindDrift * flight * 2;
            double z = Math.Cos(aimAngle) * dist + rng.Gaussian() * scatter * 0.5;
            if (z < 4) z = 4;

            var r = new CastResult { Grade = grade, X = x, Z = z, TimingError = err, HotspotIndex = -1, FlightTime = flight };
            double best = c.HotspotRadius;
            for (int i = 0; i < hotspotCount; i++)
            {
                double d = MathX.Dist(x, z, hotspots[i].X, hotspots[i].Z);
                if (d <= best) { best = d; r.HitHotspot = true; r.HotspotIndex = i; }
            }
            return r;
        }

        /// <summary>조준 미리보기: 바람·판정 오차 없이 PERFECT일 때 예상 착수점.</summary>
        public static void Preview(double aimAngle, double power, double windX, Config c, out double x, out double z)
        {
            double dist = MathX.Lerp(c.CastMinDistance, c.CastMaxDistance, MathX.Clamp01(power));
            double flight = 0.55 + dist * 0.022;
            x = Math.Sin(aimAngle) * dist + windX * c.WindDrift * flight * 2;
            z = Math.Cos(aimAngle) * dist;
        }
    }

    /// <summary>갈매기 떼·물보라 포인트 (DC-02/03). 이 근처에 반응이 몰리고, 명중 시 대물 확률 ×2.</summary>
    public struct Hotspot
    {
        public double X, Z;
    }
}
