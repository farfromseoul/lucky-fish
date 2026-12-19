using System;

namespace DeepCast.Core
{
    /// <summary>
    /// 시드 난수 (xoshiro128**). 같은 시드 = 같은 수열이라 판정·스폰·파이트가 기기·프레임률과 무관하게 재현됩니다.
    /// System.Random은 .NET 런타임마다 수열이 달라질 수 있어 쓰지 않습니다. 구조체라 복사하면 수열도 갈라집니다.
    /// </summary>
    public struct Rng
    {
        private uint _a, _b, _c, _d;

        public Rng(ulong seed)
        {
            // SplitMix64로 상태 4개를 채운다 (0 상태 방지)
            ulong z = seed;
            _a = (uint)Next64(ref z); _b = (uint)Next64(ref z); _c = (uint)Next64(ref z); _d = (uint)Next64(ref z);
            if ((_a | _b | _c | _d) == 0) _a = 1;
        }

        private static ulong Next64(ref ulong z)
        {
            z += 0x9E3779B97F4A7C15UL;
            ulong x = z;
            x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
            x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
            return x ^ (x >> 31);
        }

        private static uint Rotl(uint x, int k) => (x << k) | (x >> (32 - k));

        public uint NextUInt()
        {
            uint result = Rotl(_b * 5, 7) * 9;
            uint t = _b << 9;
            _c ^= _a; _d ^= _b; _b ^= _c; _a ^= _d;
            _c ^= t;
            _d = Rotl(_d, 11);
            return result;
        }

        /// <summary>[0, 1)</summary>
        public double NextDouble() => (NextUInt() >> 8) * (1.0 / 16777216.0);

        public double Range(double min, double max) => min + (max - min) * NextDouble();

        /// <summary>[min, maxExclusive)</summary>
        public int Range(int min, int maxExclusive)
        {
            if (maxExclusive <= min) return min;
            return min + (int)(NextDouble() * (maxExclusive - min));
        }

        public bool Chance(double p) => NextDouble() < p;

        /// <summary>-1 또는 +1</summary>
        public int Sign() => (NextUInt() & 1) == 0 ? -1 : 1;

        /// <summary>근사 정규분포 (12개 합, 할당 없음)</summary>
        public double Gaussian()
        {
            double s = 0;
            for (int i = 0; i < 12; i++) s += NextDouble();
            return s - 6.0;
        }

        /// <summary>새 시드를 파생 (판마다 독립 수열)</summary>
        public ulong DeriveSeed() => ((ulong)NextUInt() << 32) | NextUInt();
    }

    /// <summary>1/120초 고정 스텝 누산기. 렌더 프레임률(60/120Hz)과 무관하게 같은 결과를 냅니다.</summary>
    public struct FixedClock
    {
        public const double Step = 1.0 / 120.0;
        public const int MaxStepsPerFrame = 12; // 0.1초 히치까지만 따라잡고 나머지는 버린다

        private double _acc;

        /// <summary>이번 프레임에 돌릴 스텝 수.</summary>
        public int Advance(double dt)
        {
            if (dt < 0) dt = 0;
            _acc += dt;
            int n = (int)(_acc / Step + 1e-9);
            if (n > MaxStepsPerFrame)
            {
                n = MaxStepsPerFrame;
                _acc = 0;
            }
            else _acc -= n * Step;
            if (_acc < 0) _acc = 0;
            return n;
        }

        /// <summary>렌더 보간 계수 0..1</summary>
        public double Alpha => _acc / Step;

        public void Reset() => _acc = 0;
    }

    public static class MathX
    {
        public static double Clamp(double v, double lo, double hi) => v < lo ? lo : (v > hi ? hi : v);
        public static double Clamp01(double v) => Clamp(v, 0, 1);
        public static double Lerp(double a, double b, double t) => a + (b - a) * t;
        public static double InvLerp(double a, double b, double v) => Math.Abs(b - a) < 1e-12 ? 0 : (v - a) / (b - a);
        public static double Smooth01(double t) { t = Clamp01(t); return t * t * (3 - 2 * t); }

        /// <summary>프레임률 무관 지수 접근: rate는 1/초</summary>
        public static double Approach(double current, double target, double rate, double dt)
            => target + (current - target) * Math.Exp(-rate * dt);

        public static double Dist(double ax, double az, double bx, double bz)
        {
            double dx = ax - bx, dz = az - bz;
            return Math.Sqrt(dx * dx + dz * dz);
        }
    }

    /// <summary>
    /// 고정 크기 이벤트 큐. Core가 한 스텝에 낸 이벤트(소리·햅틱·연출용)를 Runtime이 프레임마다 비웁니다. 할당 없음.
    /// </summary>
    public sealed class EventQueue<T> where T : struct
    {
        private readonly T[] _items;
        public int Count { get; private set; }

        public EventQueue(int capacity) { _items = new T[capacity]; }

        public void Push(T e)
        {
            if (Count < _items.Length) _items[Count++] = e;
            else _items[_items.Length - 1] = e; // 넘치면 마지막 자리를 덮어씀 (가장 최근 우선)
        }

        public T this[int i] => _items[i];
        public void Clear() => Count = 0;
    }
}
