namespace PenguinDash.Core
{
    public enum GamePhase { Ready, Running, Paused, GameOver }

    public enum GameEvent { Start, Pause, Resume, PlayerDefeated, Retry, ReturnToTitle }

    public static class GameStateMachine
    {
        public static GamePhase? Transition(GamePhase phase, GameEvent e)
        {
            switch (phase)
            {
                case GamePhase.Ready when e == GameEvent.Start: return GamePhase.Running;
                case GamePhase.Running when e == GameEvent.Pause: return GamePhase.Paused;
                case GamePhase.Running when e == GameEvent.PlayerDefeated: return GamePhase.GameOver;
                case GamePhase.Paused when e == GameEvent.Resume: return GamePhase.Running;
                case GamePhase.Paused when e == GameEvent.ReturnToTitle: return GamePhase.Ready;
                case GamePhase.GameOver when e == GameEvent.Retry: return GamePhase.Running;
                case GamePhase.GameOver when e == GameEvent.ReturnToTitle: return GamePhase.Ready;
                default: return null;
            }
        }
    }

    /// <summary>
    /// 한 판의 진행을 소유하는 엔진 독립 세션. Unity의 MonoBehaviour는 매 프레임 Advance만 부르고 읽기만 합니다.
    /// 리트라이는 씬 재로드 없이 World 객체만 새로 만들어 1초 리트라이 예산을 지킵니다.
    /// </summary>
    public sealed class GameSession
    {
        public readonly GameConfig Config;
        public GamePhase Phase { get; private set; } = GamePhase.Ready;
        public GameWorld World { get; private set; }
        public ulong CurrentSeed { get; private set; }
        public int RunCount { get; private set; }
        public double RunTime { get; private set; }
        public SteeringMode Steering { get; private set; }

        private readonly FixedTimestep _timestep;
        private readonly ulong _baseSeed;
        private bool _worldIsFresh = true;

        public GameSession(GameConfig config, ulong seed, SteeringMode steering = SteeringMode.Swipe, FixedTimestep timestep = null)
        {
            Config = config;
            _baseSeed = seed;
            CurrentSeed = seed;
            Steering = steering;
            _timestep = timestep ?? new FixedTimestep();
            World = new GameWorld(config, seed, steering);
        }

        public double StepDuration => _timestep.StepDuration;
        public double InterpolationAlpha => _timestep.Alpha;

        /// <summary>조작 방식 변경. 다음 판부터가 아니라 지금 월드에도 바로 적용합니다.</summary>
        public void SetSteering(SteeringMode mode)
        {
            Steering = mode;
            World.Player.Steering = mode;
        }

        public void Handle(PlayerInput input)
        {
            if (Phase == GamePhase.Running) World.Handle(input);
        }

        public void SetSteerTarget(double x)
        {
            if (Phase == GamePhase.Running) World.SetSteerTarget(x);
        }

        /// <summary>자유 조향 목표를 상대 이동(키보드 누르고 있기).</summary>
        public void NudgeSteer(double direction, double dt)
        {
            if (Phase == GamePhase.Running && !World.IsDefeated) World.Player.Nudge(direction * Config.KeyboardSteerSpeed, dt);
        }

        public bool Send(GameEvent e)
        {
            var next = GameStateMachine.Transition(Phase, e);
            if (next == null) return false;
            var previous = Phase;
            Phase = next.Value;
            if (Phase == GamePhase.Running && (previous == GamePhase.Ready || previous == GamePhase.GameOver)) BeginRun();
            if (Phase == GamePhase.Ready) PrepareFreshWorld();
            if (Phase == GamePhase.Running && previous == GamePhase.Paused) _timestep.Reset();
            return true;
        }

        public int Advance(double frameDelta)
        {
            if (Phase != GamePhase.Running) return 0;
            int steps = _timestep.Consume(frameDelta);
            for (int i = 0; i < steps && Phase == GamePhase.Running; i++)
            {
                RunTime += _timestep.StepDuration;
                World.Step(_timestep.StepDuration);
                if (World.IsDefeated) Phase = GamePhase.GameOver;
            }
            return steps;
        }

        private void BeginRun()
        {
            RunTime = 0;
            if (!_worldIsFresh) PrepareFreshWorld();
            _worldIsFresh = false;
            RunCount++;
            _timestep.Reset();
        }

        private void PrepareFreshWorld()
        {
            CurrentSeed = DeriveSeed(_baseSeed, RunCount);
            World = new GameWorld(Config, CurrentSeed, Steering);
            _worldIsFresh = true;
        }

        public static ulong DeriveSeed(ulong baseSeed, int run)
        {
            unchecked { return baseSeed + (ulong)run * 0x9E3779B97F4A7C15UL; }
        }
    }
}
