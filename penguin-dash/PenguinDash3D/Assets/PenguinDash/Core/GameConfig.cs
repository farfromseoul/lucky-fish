namespace PenguinDash.Core
{
    /// <summary>
    /// GDD(docs/gdd-01-penguin-runner.md) 수치의 단일 출처. SpriteKit 코어(GameConfig.swift)와 같은 값입니다.
    /// GDD 확정 수치는 임의로 바꾸지 않습니다. 튜닝 값은 docs/tasks.md 메모에 근거를 남깁니다.
    /// </summary>
    public sealed class GameConfig
    {
        // 조작 (GDD §2)
        public int LaneCount = 3;
        /// <summary>레인 이동 보간 시간(초). Unity판은 스프링이 이 시간 안에 레인 중앙 90%에 닿도록 맞춥니다.</summary>
        public double LaneSwitchDuration = 0.10;
        public double InputBufferDuration = 0.12;
        public double SlideDuration = 0.65;
        public int AirJumpCount = 1;

        // 체력 (GDD §4)
        public int BaseHearts = 3;
        public double HitInvincibilityDuration = 1.2;
        public double CheckpointInterval = 500;

        // 피버 (GDD §5) — M2에서 사용
        public double FeverDuration = 5.0;
        public double FeverSpeedMultiplier = 1.6;

        // 손맛 (GDD §8)
        public double HitStopDuration = 0.06;
        public double RetryLatencyBudget = 1.0;

        // 점수 (GDD §5)
        public int FishJellyScore = 10;
        public int GoldenAnchovyScore = 50;
        public int GoldenAnchovyCoins = 1;

        // 튜닝 값 (GDD 미지정, SpriteKit M1과 같은 값)
        public double ViewDistance = 60;
        public double JumpVelocity = 9.5;
        public double AirJumpVelocity = 8.5;
        public double Gravity = 30;
        public double DiveVelocity = 22;
        public double HoleSlowFactor = 0.7;
        public double HoleSlowDuration = 0.6;
        public double DespawnDepth = -0.15;

        // Unity판 추가 튜닝 (부드러운 조작, docs/unity-migration.md §3)
        /// <summary>드래그 조작에서 목표 위치를 따라가는 스프링의 반응 시간(초). 짧을수록 손가락에 딱 붙습니다.</summary>
        public double DragFollowDuration = 0.10;
        /// <summary>키보드 좌우 키를 누르고 있을 때 목표 위치 이동 속도(레인/초). 에디터 시험용.</summary>
        public double KeyboardSteerSpeed = 3.2;

        // 좌우 겹침 판정 (레인 단위, 1 = 레인 간격 2.2m). 자유 조향에서 "반쯤 걸친" 위치도 자연스럽게 판정합니다.
        // 펭귄이 레인 중앙에 있으면 기존 3레인 판정과 결과가 같습니다.
        /// <summary>펭귄 몸 반폭(약 0.4m).</summary>
        public double PlayerHalfWidth = 0.18;
        /// <summary>빙하 균열 반폭(약 0.8m).</summary>
        public double HoleHalfWidth = 0.36;
        /// <summary>수집물을 먹는 좌우 거리(약 1m).</summary>
        public double CollectRadius = 0.45;

        // 아이템 (GDD §4 가속 빙판, §5 프로펠러 모자·자석)
        public double BoostDuration = 1.5;
        public double BoostSpeedMultiplier = 1.35;
        public double MagnetDuration = 6.0;
        /// <summary>자석이 끌어오는 앞쪽 거리(m). 전 레인. (튜닝 값)</summary>
        public double MagnetRange = 9.0;
        public double PropellerDuration = 4.0;
        /// <summary>프로펠러 저공 비행 높이(m). 화면용, 판정은 "지면 장애물 무시".</summary>
        public double PropellerHeight = 1.1;

        public static GameConfig Standard => new GameConfig();
    }
}
