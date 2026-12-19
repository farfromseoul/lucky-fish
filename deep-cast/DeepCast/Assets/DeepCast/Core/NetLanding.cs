using System;

namespace DeepCast.Core
{
    /// <summary>
    /// DC-11 미니게임 ② 뜰채 랜딩: 수면 위로 올라온 물고기(움직이는 원)가 뜰채 원과 겹칠 때 "떠!".
    /// PERFECT = 상처 없음 → 판매가 +30%, 어탁 ★★★. 놓치면 5% 확률로 대탈출, 3번 놓치면 어설프게 건져 NORMAL.
    /// </summary>
    public sealed class NetLanding
    {
        public double Time { get; private set; }
        public int Misses { get; private set; }
        public bool Done { get; private set; }
        public bool Escaped { get; private set; }
        public NetGrade Grade { get; private set; }
        public double Amplitude => 1.0;

        private double _omega, _phase;
        private Config _c;
        private Rng _rng;

        public void Start(Species sp, Config c, ulong seed)
        {
            _c = c;
            _rng = new Rng(seed);
            _omega = 2.0 + sp.Speed * 0.45;
            _phase = _rng.Range(0.0, Math.PI * 2);
            Time = 0; Misses = 0; Done = false; Escaped = false; Grade = NetGrade.Miss;
        }

        /// <summary>물고기 원의 위치 -1..1 (0 = 뜰채 원과 완전히 겹침)</summary>
        public double FishOffset => Math.Sin(Time * _omega + _phase) * (0.75 + 0.25 * Math.Sin(Time * 0.7));

        public void Step(double dt) { if (!Done) Time += dt; }

        public NetGrade Scoop()
        {
            if (Done) return Grade;
            double err = Math.Abs(FishOffset);
            if (err <= _c.NetPerfect) return Finish(NetGrade.Perfect);
            if (err <= _c.NetGood) return Finish(NetGrade.Good);
            Misses++;
            if (_rng.Chance(_c.NetMissEscape)) { Escaped = true; Done = true; Grade = NetGrade.Miss; return NetGrade.Miss; }
            if (Misses >= _c.NetAttempts) return Finish(NetGrade.Normal);
            _phase += 1.3; // 놓치면 물고기가 놀라 자리를 바꾼다
            return NetGrade.Miss;
        }

        private NetGrade Finish(NetGrade g) { Grade = g; Done = true; return g; }
    }
}
