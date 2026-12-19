using System;

namespace DeepCast.Core
{
    /// <summary>물속 반응 하나 (물고기 한 마리 또는 한 떼). 플레이어에게는 탐지기로만 보입니다.</summary>
    public struct Contact
    {
        public bool Alive;
        public int SpeciesIndex;   // Catalog.AllSpecies 인덱스
        public int Count;          // 떼 마릿수 (단독 = 1)
        public double X, Z;        // 배 기준 수평 위치(m)
        public double Depth;       // m
        public double DriftX, DriftZ;
        public bool NearHotspot;
        public double Spooked;     // > 0이면 이 시간(s) 동안 입질 안 함 (빈챔질로 놀람)

        public Species Species => Catalog.AllSpecies[SpeciesIndex];
    }

    /// <summary>
    /// 낚시터의 물속 (DC-04 어군탐지기의 실제 데이터). 탐지기 표시와 입질 후보가 같은 배열에서 나오므로
    /// "반응은 실제 스폰 테이블과 일치"가 구조적으로 보장됩니다.
    /// </summary>
    public sealed class WaterColumn
    {
        public const int MaxContacts = 16;
        public readonly Contact[] Contacts = new Contact[MaxContacts];
        public readonly Hotspot[] Hotspots = new Hotspot[2];
        public int HotspotCount { get; private set; }

        public Spot Spot { get; private set; }
        public TimeOfDay Time { get; private set; }
        public Season Season { get; private set; }

        // 미끼 슬롯 버프 (DC-13)
        public double RareMult = 1;
        public double UnregisteredMult = 1;
        public Func<int, bool> IsRegistered; // 도감 등록 여부 (null이면 무시)

        private readonly double[] _weights = new double[64];
        private readonly int[] _indices = new int[64];
        private int _poolCount;

        public void Setup(Spot spot, TimeOfDay time, Season season, ref Rng rng, Config c)
        {
            Spot = spot;
            Time = time;
            Season = season;
            for (int i = 0; i < MaxContacts; i++) Contacts[i].Alive = false;

            HotspotCount = spot.Fish.Length > 0 ? 1 + (rng.Chance(0.45) ? 1 : 0) : 0;
            for (int i = 0; i < HotspotCount; i++)
                {
                    double hz = rng.Range(16.0, 32.0);
                    Hotspots[i] = new Hotspot { X = rng.Range(-0.22, 0.22) * hz, Z = hz }; // 세로 화면 시야(약 ±13°) 안
                }

            RebuildPool();
            int n = rng.Range(c.ContactsMin, c.ContactsMax + 1);
            for (int i = 0; i < n; i++) Spawn(ref rng, i < HotspotCount * 2 ? i / 2 : -1);
        }

        /// <summary>시간대·계절·버프를 반영한 출현 가중치 표를 다시 만든다.</summary>
        public void RebuildPool()
        {
            _poolCount = 0;
            if (Spot == null) return;
            foreach (var f in Spot.Fish)
            {
                var sp = Catalog.Get(f.SpeciesId);
                if (sp == null || (sp.Seasons & Season) == 0) continue;
                double w = f.Weight * sp.TimeWeight(Time);
                if (sp.Rarity >= Rarity.Rare) w *= RareMult;
                int idx = Catalog.IndexOf(sp);
                if (IsRegistered != null && !IsRegistered(idx)) w *= UnregisteredMult;
                if (w <= 0) continue;
                _weights[_poolCount] = w;
                _indices[_poolCount] = idx;
                _poolCount++;
            }
        }

        /// <summary>현재 조건에서 어종이 반응으로 뽑힐 확률 (화면 확률표·테스트용).</summary>
        public double Probability(int speciesIndex)
        {
            double sum = 0, mine = 0;
            for (int i = 0; i < _poolCount; i++) { sum += _weights[i]; if (_indices[i] == speciesIndex) mine += _weights[i]; }
            return sum > 0 ? mine / sum : 0;
        }

        public int PickSpecies(ref Rng rng)
        {
            double sum = 0;
            for (int i = 0; i < _poolCount; i++) sum += _weights[i];
            double r = rng.NextDouble() * sum;
            for (int i = 0; i < _poolCount; i++)
            {
                r -= _weights[i];
                if (r < 0) return _indices[i];
            }
            return _poolCount > 0 ? _indices[_poolCount - 1] : -1;
        }

        /// <summary>바닥 수심: 멀어질수록 깊어짐 (배 앞 40m에서 최대).</summary>
        public double BottomAt(double x, double z)
        {
            if (Spot == null) return 5;
            double t = MathX.Clamp01(z / 40.0);
            double wobble = Math.Sin(x * 0.21 + z * 0.13) * 0.08 + Math.Sin(x * 0.07 - z * 0.31) * 0.05;
            return Math.Max(1.0, MathX.Lerp(Spot.DepthMin, Spot.DepthMax, t) * (1 + wobble));
        }

        public void Spawn(ref Rng rng, int hotspot)
        {
            int slot = -1;
            for (int i = 0; i < MaxContacts; i++) if (!Contacts[i].Alive) { slot = i; break; }
            if (slot < 0) return;
            int si = PickSpecies(ref rng);
            if (si < 0) return;
            var sp = Catalog.AllSpecies[si];

            double x, z;
            if (hotspot >= 0 && hotspot < HotspotCount)
            {
                x = Hotspots[hotspot].X + rng.Range(-2.5, 2.5);
                z = Hotspots[hotspot].Z + rng.Range(-2.5, 2.5);
            }
            else
            {
                z = rng.Range(7.0, 40.0);
                x = rng.Range(-1.0, 1.0) * (z * 0.3 + 1.5);
            }
            double bottom = BottomAt(x, z);
            double lo = Math.Max(0.5, sp.DepthMin), hi = Math.Min(sp.DepthMax, bottom - 0.3);
            double depth = hi > lo ? rng.Range(lo, hi) : Math.Max(0.5, bottom - 0.5);
            Contacts[slot] = new Contact
            {
                Alive = true, SpeciesIndex = si, X = x, Z = z, Depth = depth,
                Count = sp.Schooling ? rng.Range(4, 12) : (rng.Chance(0.2) ? 2 : 1),
                DriftX = rng.Range(-0.25, 0.25), DriftZ = rng.Range(-0.2, 0.2),
                NearHotspot = hotspot >= 0,
            };
        }

        /// <summary>반응이 천천히 떠돈다. 밑밥이 있으면 그쪽으로 모인다.</summary>
        public void Step(double dt, bool chum, double chumX, double chumZ)
        {
            for (int i = 0; i < MaxContacts; i++)
            {
                ref var k = ref Contacts[i];
                if (!k.Alive) continue;
                if (k.Spooked > 0) k.Spooked -= dt;
                double vx = k.DriftX, vz = k.DriftZ;
                if (chum)
                {
                    double d = MathX.Dist(k.X, k.Z, chumX, chumZ);
                    if (d > 0.5 && d < 18) { vx += (chumX - k.X) / d * 0.9; vz += (chumZ - k.Z) / d * 0.9; }
                }
                k.X = MathX.Clamp(k.X + vx * dt, -20, 20);
                k.Z = MathX.Clamp(k.Z + vz * dt, 5, 44);
                if (k.X <= -20 || k.X >= 20) k.DriftX = -k.DriftX;
                if (k.Z <= 5 || k.Z >= 44) k.DriftZ = -k.DriftZ;
            }
        }

        public double DepthFactor(double rigDepth, double contactDepth, Config c)
            => Math.Abs(rigDepth - contactDepth) <= c.DepthMatchRange ? 1.0 : c.OffDepthFactor;

        /// <summary>찌 주변 반응 중 이번 스텝에 입질하러 오는 반응을 고른다. 없으면 -1.</summary>
        public int RollBite(double floatX, double floatZ, double rigDepth, double biteMult, double dt, ref Rng rng, Config c)
        {
            for (int i = 0; i < MaxContacts; i++)
            {
                ref var k = ref Contacts[i];
                if (!k.Alive || k.Spooked > 0) continue;
                double d = MathX.Dist(k.X, k.Z, floatX, floatZ);
                if (d > c.SonarRadius) continue;
                var sp = k.Species;
                double near = 1 - d / c.SonarRadius * 0.6;
                double rate = c.BiteRatePerSecond * DepthFactor(rigDepth, k.Depth, c) * (1 - sp.Wariness * 0.7)
                              * near * Math.Sqrt(k.Count) * biteMult;
                if (rng.NextDouble() < rate * dt) return i;
            }
            return -1;
        }

        public void Remove(int i) { if (i >= 0 && i < MaxContacts) Contacts[i].Alive = false; }
    }

    /// <summary>탐지기 화면 한 줄 (예: "중형 2 · 23m", "대형 1 · 15m 방어?").</summary>
    public struct SonarBlip
    {
        public int ContactIndex;
        public SonarClass Class;
        public int Count;
        public double Depth;
        public double Distance;     // 스캔 지점에서의 수평 거리
        public bool NameKnown;      // 학습 + 탐지기 Lv.3
        public bool Learned;        // 학습만 됨 (Lv.3 미만이면 이름 대신 "?")
        public int SpeciesIndex;    // NameKnown일 때만 화면에 쓰세요
        public bool DepthMatch;     // 채비 수심과 맞음
    }

    public static class SonarReader
    {
        /// <summary>스캔 지점 주변 반응을 out 배열에 채운다 (할당 없음). 반환: 개수.</summary>
        public static int Scan(WaterColumn w, double x, double z, double rigDepth, int finderLevel,
            Func<int, bool> learned, Config c, SonarBlip[] output)
        {
            int n = 0;
            for (int i = 0; i < WaterColumn.MaxContacts && n < output.Length; i++)
            {
                ref var k = ref w.Contacts[i];
                if (!k.Alive) continue;
                double d = MathX.Dist(k.X, k.Z, x, z);
                if (d > c.SonarRadius) continue;
                bool isLearned = learned != null && learned(k.SpeciesIndex);
                output[n++] = new SonarBlip
                {
                    ContactIndex = i, Class = k.Species.SonarClass, Count = k.Count, Depth = k.Depth, Distance = d,
                    Learned = isLearned, NameKnown = isLearned && finderLevel >= c.FinderNameLevel,
                    SpeciesIndex = k.SpeciesIndex, DepthMatch = w.DepthFactor(rigDepth, k.Depth, c) >= 1,
                };
            }
            return n;
        }

        public static string ClassLabel(SonarClass c)
        {
            switch (c)
            {
                case SonarClass.SmallSchool: return "소형 떼";
                case SonarClass.Medium: return "중형";
                case SonarClass.Large: return "대형";
                default: return "희귀";
            }
        }
    }
}
