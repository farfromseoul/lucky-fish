using System.Collections.Generic;

namespace PenguinDash.Core
{
    /// <summary>트랙 오브젝트 종류 (GDD §4, §5). 물개·얼음별은 M2 후반.</summary>
    public enum TrackObjectKind { FishJelly, GoldenAnchovy, IceHole, IceArch, BoostPad, Magnet, Propeller }

    public static class TrackObjectKindUtil
    {
        public const int Count = 7;

        public static bool IsObstacle(this TrackObjectKind k) => k == TrackObjectKind.IceHole || k == TrackObjectKind.IceArch;

        /// <summary>먹으면 효과가 생기는 아이템(가속 빙판 포함).</summary>
        public static bool IsItem(this TrackObjectKind k) =>
            k == TrackObjectKind.BoostPad || k == TrackObjectKind.Magnet || k == TrackObjectKind.Propeller;

        /// <summary>진행 방향 판정 길이(m).</summary>
        public static double Length(this TrackObjectKind k)
        {
            switch (k)
            {
                case TrackObjectKind.IceHole: return 2.4;
                case TrackObjectKind.IceArch: return 1.0;
                default: return 0;
            }
        }
    }

    public struct TrackObject
    {
        public int Id;
        public TrackObjectKind Kind;
        /// <summary>null이면 3레인 전체(고드름 아치).</summary>
        public Lane? Lane;
        /// <summary>트랙 시작점에서의 거리(m). 앞쪽 끝.</summary>
        public double Distance;
        /// <summary>지면에서의 높이(m). 수집물만.</summary>
        public double Height;
        /// <summary>이미 판정이 끝난 장애물(화면엔 남음).</summary>
        public bool IsResolved;

        public bool Occupies(Lane lane) => Lane == null || Lane == lane;
    }

    /// <summary>
    /// 랜덤 난이도 스포너 (사용자 요청 2026-12-17: "난이도는 랜덤으로").
    /// - 판마다 시드로 정한 난이도 계수(0.7~1.3)가 패턴 간격과 어려운 패턴 비율을 바꿉니다.
    /// - 패턴마다 쉬움/보통/어려움을 굴려 뽑습니다. 구역이 오를수록 어려움 확률이 조금씩 올라갑니다.
    /// - 4~7패턴마다 아이템(가속 빙판·자석·프로펠러 모자) 패턴이 섞입니다.
    /// - 균열은 한 지점에서 최대 2레인까지만 막아 항상 피할 길이 있습니다.
    /// </summary>
    public sealed class TrackSpawner
    {
        public enum Pattern { JellyLine, HoleWithReward, DoubleHole, ArchTunnel, JumpThenSlide, Item }

        public const double StartGrace = 45;
        public const double JellySpacing = 3.2;

        private static readonly Pattern[] Easy = { Pattern.JellyLine, Pattern.HoleWithReward };
        private static readonly Pattern[] Normal = { Pattern.HoleWithReward, Pattern.ArchTunnel, Pattern.JellyLine };
        private static readonly Pattern[] Hard = { Pattern.DoubleHole, Pattern.JumpThenSlide, Pattern.ArchTunnel };

        private SeededRandom _rng;
        private int _nextId;
        private int _patternsPlaced;
        private int _nextItemAt;
        public double Cursor { get; private set; } = StartGrace;
        /// <summary>이번 판 난이도 계수(0.7 쉬움 ~ 1.3 어려움).</summary>
        public double Difficulty { get; }
        public Pattern LastPattern { get; private set; }

        public TrackSpawner(ulong seed)
        {
            _rng = new SeededRandom(seed);
            Difficulty = 0.7 + Rand01() * 0.6;
            _nextItemAt = 3 + (int)(_rng.Next() % 3);
        }

        private double Rand01() => (_rng.Next() >> 11) * (1.0 / (1UL << 53));

        /// <summary>어려운 패턴이 뽑힐 확률.</summary>
        public static double HardChance(double difficulty, int zoneIndex) =>
            System.Math.Min(0.6, 0.1 + (difficulty - 0.7) * 0.4 + zoneIndex * 0.06);

        public void Fill(double horizon, List<TrackObject> objects)
        {
            while (Cursor < horizon)
            {
                int zone = SpeedCurve.ZoneIndex(Cursor);
                Pattern pattern;
                if (_patternsPlaced == 0) pattern = Pattern.JellyLine; // 첫 패턴은 숨 고르기
                else if (_patternsPlaced >= _nextItemAt)
                {
                    pattern = Pattern.Item;
                    _nextItemAt = _patternsPlaced + 4 + (int)(_rng.Next() % 4);
                }
                else
                {
                    double roll = Rand01();
                    double hard = HardChance(Difficulty, zone);
                    var pool = roll < hard ? Hard : roll < hard + 0.4 ? Normal : Easy;
                    pattern = pool[(int)(_rng.Next() % (ulong)pool.Length)];
                }
                LastPattern = pattern;
                double length = Place(pattern, Cursor, objects);
                _patternsPlaced++;
                // 패턴 사이 간격도 랜덤: 기본 0.55초 거리 × (0.8~1.4) ÷ 난이도
                double gap = SpeedCurve.BaseSpeed(Cursor) * 0.55 * (0.8 + Rand01() * 0.6) / Difficulty;
                Cursor += length + System.Math.Max(SpeedCurve.BaseSpeed(Cursor) * 0.35, gap);
            }
        }

        private double Place(Pattern p, double d, List<TrackObject> o)
        {
            switch (p)
            {
                case Pattern.JellyLine:
                {
                    var lane = RandomLane();
                    int count = 5 + (int)(_rng.Next() % 4);
                    Jellies(lane, d, count, 0.5, o);
                    return count * JellySpacing;
                }
                case Pattern.HoleWithReward:
                {
                    var hole = RandomLane();
                    Add(TrackObjectKind.IceHole, hole, d + 10, 0, o);
                    Add(TrackObjectKind.GoldenAnchovy, hole, d + 11.2, 2.0, o);
                    Jellies(OtherLane(hole), d, 6, 0.5, o);
                    return 6 * JellySpacing + 4;
                }
                case Pattern.DoubleHole:
                {
                    var free = RandomLane();
                    foreach (var lane in LaneUtil.All)
                        if (lane != free) Add(TrackObjectKind.IceHole, lane, d + 10, 0, o);
                    Jellies(free, d + 2, 6, 0.5, o);
                    return 6 * JellySpacing + 6;
                }
                case Pattern.ArchTunnel:
                    Add(TrackObjectKind.IceArch, null, d + 12, 0, o);
                    Jellies(RandomLane(), d + 6, 5, 0.3, o);
                    return 5 * JellySpacing + 8;
                case Pattern.JumpThenSlide:
                {
                    var hole = RandomLane();
                    Add(TrackObjectKind.IceHole, hole, d + 8, 0, o);
                    Add(TrackObjectKind.IceArch, null, d + 24, 0, o);
                    Jellies(hole, d + 14, 4, 0.3, o);
                    return 30;
                }
                default: // Item
                {
                    ulong r = _rng.Next() % 3;
                    var kind = r == 0 ? TrackObjectKind.BoostPad : r == 1 ? TrackObjectKind.Magnet : TrackObjectKind.Propeller;
                    var lane = RandomLane();
                    Add(kind, lane, d + 4, kind == TrackObjectKind.BoostPad ? 0 : 0.9, o);
                    // 아이템 뒤에 세 레인 젤리 → 자석·가속의 쾌감
                    foreach (var l in LaneUtil.All) Jellies(l, d + 10, 6, 0.5, o);
                    return 10 + 6 * JellySpacing;
                }
            }
        }

        private void Jellies(Lane lane, double from, int count, double height, List<TrackObject> o)
        {
            for (int i = 0; i < count; i++) Add(TrackObjectKind.FishJelly, lane, from + i * JellySpacing, height, o);
        }

        private void Add(TrackObjectKind kind, Lane? lane, double d, double height, List<TrackObject> o)
        {
            o.Add(new TrackObject { Id = _nextId++, Kind = kind, Lane = lane, Distance = d, Height = height });
        }

        private Lane RandomLane() => LaneUtil.All[(int)(_rng.Next() % 3)];

        private Lane OtherLane(Lane lane)
        {
            int step = 1 + (int)(_rng.Next() % 2);
            return (Lane)(((int)lane + 1 + step) % 3 - 1);
        }
    }
}
