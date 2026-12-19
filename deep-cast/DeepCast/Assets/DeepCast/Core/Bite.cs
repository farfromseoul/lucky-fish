namespace DeepCast.Core
{
    public enum StrikeResult { None, TooEarly, Perfect, Good, TooLate }

    /// <summary>
    /// DC-05 입질 타임라인: 예신(톡·꿈틀) n번 → 본신(찌가 쑥) → 창이 닫히면 놓침.
    /// 어종마다 예신 횟수·간격·본신 창이 달라 "정체 추리"의 단서가 됩니다.
    /// </summary>
    public struct BiteTimeline
    {
        public const int MaxNibbles = 6;
        public int NibbleCount;
        public double N0, N1, N2, N3, N4, N5; // 예신 시각(s) — 고정 크기라 할당 없음
        public double MainAt;     // 본신 시작
        public double MainWindow; // 본신 길이

        public double Nibble(int i)
        {
            switch (i) { case 0: return N0; case 1: return N1; case 2: return N2; case 3: return N3; case 4: return N4; default: return N5; }
        }

        private void SetNibble(int i, double v)
        {
            switch (i) { case 0: N0 = v; break; case 1: N1 = v; break; case 2: N2 = v; break; case 3: N3 = v; break; case 4: N4 = v; break; default: N5 = v; break; }
        }

        public static BiteTimeline Create(Species sp, ref Rng rng)
        {
            var b = new BiteTimeline();
            int n = rng.Range(sp.NibbleMin, sp.NibbleMax + 1);
            if (n > MaxNibbles) n = MaxNibbles;
            b.NibbleCount = n;
            double t = rng.Range(0.3, 0.8);
            for (int i = 0; i < n; i++)
            {
                b.SetNibble(i, t);
                t += sp.NibbleGap * rng.Range(0.6, 1.4);
            }
            b.MainAt = t + (n > 0 ? rng.Range(0.2, 0.6) : 0);
            b.MainWindow = sp.MainWindow * rng.Range(0.85, 1.15);
            return b;
        }

        public double End => MainAt + MainWindow;

        /// <summary>시각 t에서 찌의 잠김 정도 0(떠 있음)..1(완전히 잠김). 렌더용.</summary>
        public double FloatSink(double t)
        {
            if (t >= MainAt && t <= End)
            {
                double k = (t - MainAt) / 0.12;
                return k > 1 ? 1 : k;
            }
            if (t > End) return 0;
            double s = 0;
            for (int i = 0; i < NibbleCount; i++)
            {
                double d = t - Nibble(i);
                if (d >= 0 && d < 0.35)
                {
                    double bump = d < 0.08 ? d / 0.08 : 1 - (d - 0.08) / 0.27;
                    double v = 0.28 * bump;
                    if (v > s) s = v;
                }
            }
            return s;
        }

        /// <summary>챔질(탭) 판정. t = 입질 시작부터 탭까지(s).</summary>
        public StrikeResult Judge(double t, Config c)
        {
            if (t < MainAt) return StrikeResult.TooEarly;
            if (t > End) return StrikeResult.TooLate;
            return t - MainAt <= c.StrikePerfectWindow ? StrikeResult.Perfect : StrikeResult.Good;
        }
    }
}
