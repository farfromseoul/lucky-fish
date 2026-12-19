using System;

namespace DeepCast.Core
{
    public enum Water { Fresh, Salt }

    public enum Rarity { Common, Uncommon, Rare, Legend }

    /// <summary>탐지기에 찍히는 반응 종류 (DC-04). 어종이 아니라 크기·희귀도로만 보입니다.</summary>
    public enum SonarClass { SmallSchool, Medium, Large, Rare }

    public enum TimeOfDay { Day, Dusk, Night }

    [Flags]
    public enum Season { None = 0, Spring = 1, Summer = 2, Autumn = 4, Winter = 8, All = 15 }

    /// <summary>실루엣·모델 형태 (Runtime이 이 값으로 몸통 메시를 만듭니다).</summary>
    public enum BodyShape { Carp, Crucian, Torpedo, Perch, Bass, Sunfish, Catfish, Eel, Flatfish, Rockfish, Goby, Bream, Smelt }

    /// <summary>
    /// 어종 한 종의 게임 데이터. 수치는 "실제 어종의 느낌"을 살린 게임용 값입니다(학술 수치 아님).
    /// 길이(cm)는 낚시로 흔히 올라오는 범위, 무게는 kg = WeightK × (길이m)³.
    /// </summary>
    public sealed class Species
    {
        public string Id;
        public string Name;       // 한글명
        public string Hanja;      // 한자명 (없으면 빈 문자열)
        public string Latin;
        public Water Water;
        public Rarity Rarity;
        public BodyShape Shape;

        // 크기
        public double LenMin, LenMax;   // cm, 잡히는 범위 (상위 1%가 LenMax 근처)
        public double WeightK;          // kg = K × (L/100)³

        // 서식
        public double DepthMin, DepthMax; // m
        public double DayW = 1, DuskW = 1, NightW = 1; // 시간대 가중치
        public Season Seasons = Season.All;
        public bool Schooling;          // 떼로 다님 (탐지기 "소형 떼")

        // 입질 (DC-05): 예신 횟수·간격, 본신 창 길이(s)
        public int NibbleMin, NibbleMax;
        public double NibbleGap;        // 예신 사이 평균 간격(s)
        public double MainWindow;       // 찌가 잠겨 있는 시간(s) = 챔질 가능 시간
        public double Wariness;         // 0..1, 높을수록 입질이 드묾

        // 파이트 (DC-07): 0..1 정규화 수치
        public double Power;            // 당기는 힘 (줄 강도 대비)
        public double Stamina;          // 지구력 (클수록 오래 버팀)
        public double DashRate;         // 초당 돌진 확률
        public double JumpRate;         // 초당 바늘털이 확률 (0이면 안 뜀)
        public double Speed;            // 헤엄 속도 m/s (줄을 차고 나가는 속도)

        // 경제·도감
        public int PricePerKg;          // G
        public string Desc;             // 짧은 생태 설명
        public string Hint;             // 미포획 시 힌트

        public SonarClass SonarClass
        {
            get
            {
                if (Rarity >= Rarity.Rare) return SonarClass.Rare;
                if (Schooling) return SonarClass.SmallSchool;
                return LenMax >= 70 ? SonarClass.Large : SonarClass.Medium;
            }
        }

        public double WeightKg(double lengthCm) => WeightK * Math.Pow(lengthCm / 100.0, 3);

        /// <summary>이 어종의 "보통" 무게 (길이 범위 중앙)</summary>
        public double TypicalKg => WeightKg((LenMin + LenMax) * 0.5);

        public double TimeWeight(TimeOfDay t) => t == TimeOfDay.Day ? DayW : (t == TimeOfDay.Dusk ? DuskW : NightW);
    }
}
