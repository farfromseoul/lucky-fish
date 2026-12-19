using System;

namespace PenguinDash.Core
{
    /// <summary>3레인. 값은 중앙 기준 오프셋(-1, 0, +1).</summary>
    public enum Lane { Left = -1, Center = 0, Right = 1 }

    public static class LaneUtil
    {
        public static readonly Lane[] All = { Lane.Left, Lane.Center, Lane.Right };

        public static double Offset(this Lane lane) => (int)lane;

        /// <summary>한 칸 이동한 레인. 트랙 밖이면 null.</summary>
        public static Lane? Shifted(this Lane lane, int delta)
        {
            int v = (int)lane + delta;
            if (v < -1 || v > 1) return null;
            return (Lane)v;
        }

        /// <summary>연속 좌표(-1..1)에서 가장 가까운 레인. 충돌 판정 기준.</summary>
        public static Lane Nearest(double x)
        {
            if (x <= -0.5) return Lane.Left;
            if (x >= 0.5) return Lane.Right;
            return Lane.Center;
        }
    }

    /// <summary>재현 가능한 트랙 생성을 위한 SplitMix64. Swift 코어와 같은 수열을 냅니다.</summary>
    public struct SeededRandom
    {
        private ulong _state;
        public SeededRandom(ulong seed) { _state = seed; }

        public ulong Next()
        {
            unchecked
            {
                _state += 0x9E3779B97F4A7C15UL;
                ulong z = _state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }
    }

    /// <summary>구역 정의 (GDD §6).</summary>
    public readonly struct Zone
    {
        public readonly int Index;
        public readonly string Name;
        public readonly double Start;
        public readonly double? End;
        public readonly double StartSpeed;
        public readonly double EndSpeed;

        public Zone(int index, string name, double start, double? end, double startSpeed, double endSpeed)
        {
            Index = index; Name = name; Start = start; End = end; StartSpeed = startSpeed; EndSpeed = endSpeed;
        }
    }

    public static class SpeedCurve
    {
        public static readonly Zone[] Zones =
        {
            new Zone(1, "백야 빙원",   0,    500,  18, 22),
            new Zone(2, "오로라 협곡", 500,  1000, 22, 26),
            new Zone(3, "심야 빙산",   1000, 1500, 26, 30),
            new Zone(4, "수정 동굴",   1500, 2000, 30, 34),
            new Zone(5, "남극점 기지", 2000, null, 34, 40),
        };

        /// <summary>Zone 5의 34→40 상승 구간 길이(튜닝 가정, tasks.md 질문 참조).</summary>
        public const double FinalZoneRampLength = 500;
        public const double MaxSpeed = 40;

        public static int ZoneIndex(double distance)
        {
            int i = Zones.Length - 1;
            while (i > 0 && distance < Zones[i].Start) i--;
            return i;
        }

        public static double BaseSpeed(double distance)
        {
            double d = Math.Max(0, distance);
            Zone z = Zones[ZoneIndex(d)];
            double length = (z.End ?? (z.Start + FinalZoneRampLength)) - z.Start;
            double t = Math.Min(1, (d - z.Start) / length);
            return Math.Min(MaxSpeed, z.StartSpeed + (z.EndSpeed - z.StartSpeed) * t);
        }
    }

    /// <summary>1/120초 고정 스텝 누산기. 화면 주사율(60/120Hz)과 무관하게 같은 판정을 냅니다.</summary>
    public sealed class FixedTimestep
    {
        public readonly double StepDuration;
        public readonly int MaxStepsPerFrame;
        private double _accumulator;

        public FixedTimestep(double stepDuration = 1.0 / 120.0, int maxStepsPerFrame = 8)
        {
            StepDuration = stepDuration;
            MaxStepsPerFrame = maxStepsPerFrame;
        }

        /// <summary>렌더 보간 비율(0..1): 마지막 스텝 이후 남은 시간.</summary>
        public double Alpha => _accumulator / StepDuration;

        public int Consume(double frameDelta)
        {
            if (frameDelta <= 0) return 0;
            _accumulator += frameDelta;
            int steps = (int)Math.Floor(_accumulator / StepDuration + 1e-9);
            if (steps > MaxStepsPerFrame)
            {
                // 히치 클램프: 긴 멈춤 뒤에 세계가 순간이동하지 않게
                steps = MaxStepsPerFrame;
                _accumulator = 0;
                return steps;
            }
            _accumulator = Math.Max(0, _accumulator - steps * StepDuration);
            return steps;
        }

        public void Reset() => _accumulator = 0;
    }
}
