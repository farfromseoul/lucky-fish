using System;
using System.Collections.Generic;

namespace PenguinDash.Core
{
    public enum WorldEventType { Collected, Hit, ZoneEntered, Defeated }

    public struct WorldEvent
    {
        public WorldEventType Type;
        public TrackObjectKind Kind;
        public Lane Lane;
        public double Height;
        public int ZoneIndex;
        public int ObjectId;
    }

    /// <summary>한 판의 질주 시뮬레이션. SpriteKit GameWorld와 같은 규칙입니다.</summary>
    public sealed class GameWorld
    {
        public readonly GameConfig Config;
        public readonly PlayerState Player = new PlayerState();

        public double Distance { get; private set; }
        public double Speed { get; private set; }
        public int Hearts { get; private set; }
        public int Score { get; private set; }
        public int Coins { get; private set; }
        public int JelliesCollected { get; private set; }
        public int ZoneIndex { get; private set; }
        public double InvincibleRemaining { get; private set; }
        public double SlowRemaining { get; private set; }
        public double HitStopRemaining { get; private set; }
        public bool IsDefeated { get; private set; }
        public bool IsInvincible => InvincibleRemaining > 0;

        // 아이템 남은 시간(초)
        public double BoostRemaining { get; private set; }
        public double MagnetRemaining { get; private set; }
        public double PropellerRemaining { get; private set; }
        public bool IsFlying => PropellerRemaining > 0;
        /// <summary>이번 판 난이도 계수(0.7~1.3, 랜덤).</summary>
        public double Difficulty => _spawner.Difficulty;

        // 렌더 보간용 직전 스텝 값
        public double PrevDistance { get; private set; }
        public double PrevLateralX { get; private set; }
        public double PrevHeight { get; private set; }

        public readonly List<TrackObject> Objects = new List<TrackObject>(256);
        public readonly List<PlayerAction> PlayerActions = new List<PlayerAction>(32);
        public readonly List<WorldEvent> Events = new List<WorldEvent>(64);

        private readonly TrackSpawner _spawner;

        public GameWorld(GameConfig config, ulong seed, SteeringMode steering = SteeringMode.Swipe)
        {
            Config = config;
            Hearts = config.BaseHearts;
            Speed = SpeedCurve.BaseSpeed(0);
            Player.Steering = steering;
            _spawner = new TrackSpawner(seed);
            _spawner.Fill(config.ViewDistance * 1.1, Objects);
        }

        public void Handle(PlayerInput input)
        {
            if (IsDefeated) return;
            Player.Handle(input, Config, PlayerActions);
        }

        public void SetSteerTarget(double x)
        {
            if (IsDefeated) return;
            Player.SetSteerTarget(x);
        }

        public void ClearFrameEvents()
        {
            PlayerActions.Clear();
            Events.Clear();
        }

        public void Step(double dt)
        {
            PrevDistance = Distance;
            PrevLateralX = Player.LateralX;
            PrevHeight = Player.Height;
            if (IsDefeated) return;

            if (HitStopRemaining > 0)
            {
                HitStopRemaining = Math.Max(0, HitStopRemaining - dt);
                return;
            }

            if (InvincibleRemaining > 0) InvincibleRemaining = Math.Max(0, InvincibleRemaining - dt);
            if (SlowRemaining > 0) SlowRemaining = Math.Max(0, SlowRemaining - dt);
            if (BoostRemaining > 0) BoostRemaining = Math.Max(0, BoostRemaining - dt);
            if (MagnetRemaining > 0) MagnetRemaining = Math.Max(0, MagnetRemaining - dt);
            if (PropellerRemaining > 0) PropellerRemaining = Math.Max(0, PropellerRemaining - dt);

            Player.Step(dt, Config, PlayerActions);

            Speed = SpeedCurve.BaseSpeed(Distance)
                    * (SlowRemaining > 0 ? Config.HoleSlowFactor : 1)
                    * (BoostRemaining > 0 ? Config.BoostSpeedMultiplier : 1);
            double previous = Distance;
            Distance += Speed * dt;

            int zone = SpeedCurve.ZoneIndex(Distance);
            if (zone != ZoneIndex)
            {
                ZoneIndex = zone;
                Events.Add(new WorldEvent { Type = WorldEventType.ZoneEntered, ZoneIndex = zone });
            }

            ResolveCollisions(previous, Distance);
            DespawnPassed();
            _spawner.Fill(Distance + Config.ViewDistance * 1.1, Objects);
        }

        private void ResolveCollisions(double previous, double current)
        {
            int i = 0;
            while (i < Objects.Count)
            {
                var o = Objects[i];
                // 자석: 앞쪽 MagnetRange 안의 젤리·멸치는 레인과 높이에 상관없이 끌려와 먹힘
                double reachAhead = (MagnetRemaining > 0 && !o.Kind.IsObstacle() && !o.Kind.IsItem()) ? Config.MagnetRange : 0;
                if (o.IsResolved || o.Distance > current + reachAhead) { i++; continue; }
                if (o.Kind.IsObstacle())
                {
                    if (current <= o.Distance + o.Kind.Length() && Overlaps(o, Config.HoleHalfWidth + Config.PlayerHalfWidth) && Collides(o.Kind))
                    {
                        o.IsResolved = true;
                        Objects[i] = o;
                        ApplyHit(o.Kind, o.Id);
                        if (IsDefeated) return;
                    }
                    i++;
                }
                else
                {
                    bool magnetPull = MagnetRemaining > 0 && !o.Kind.IsItem() && o.Distance > previous - 1;
                    if (magnetPull || (o.Distance > previous && Overlaps(o, Config.CollectRadius) && (IsFlying || o.Kind == TrackObjectKind.BoostPad || Reaches(o.Height))))
                    {
                        Collect(o);
                        Objects.RemoveAt(i);
                        continue;
                    }
                    i++;
                }
            }
        }

        /// <summary>좌우로 겹치는지. 레인이 없는 오브젝트(고드름 아치)는 트랙 전체.</summary>
        private bool Overlaps(in TrackObject o, double reach)
        {
            if (o.Lane == null) return true;
            return Math.Abs(Player.LateralX - o.Lane.Value.Offset()) < reach;
        }

        private bool Collides(TrackObjectKind kind)
        {
            switch (kind)
            {
                case TrackObjectKind.IceHole: return Player.Height < 0.25 && !IsFlying; // 프로펠러: 지면 장애물 무시
                case TrackObjectKind.IceArch: return !Player.IsSliding;
                default: return false;
            }
        }

        private bool Reaches(double h)
        {
            double body = Player.IsSliding ? 0.6 : 1.0;
            return h >= Player.Height - 0.3 && h <= Player.Height + body + 0.3;
        }

        private void ApplyHit(TrackObjectKind kind, int id)
        {
            if (IsInvincible) return;
            Hearts--;
            InvincibleRemaining = Config.HitInvincibilityDuration;
            HitStopRemaining = Config.HitStopDuration;
            if (kind == TrackObjectKind.IceHole) SlowRemaining = Config.HoleSlowDuration;
            Events.Add(new WorldEvent { Type = WorldEventType.Hit, Kind = kind, ObjectId = id });
            if (Hearts <= 0)
            {
                Hearts = 0;
                IsDefeated = true;
                Events.Add(new WorldEvent { Type = WorldEventType.Defeated });
            }
        }

        private void Collect(TrackObject o)
        {
            switch (o.Kind)
            {
                case TrackObjectKind.FishJelly:
                    Score += Config.FishJellyScore;
                    JelliesCollected++;
                    break;
                case TrackObjectKind.GoldenAnchovy:
                    Score += Config.GoldenAnchovyScore;
                    Coins += Config.GoldenAnchovyCoins;
                    break;
                case TrackObjectKind.BoostPad:
                    BoostRemaining = Config.BoostDuration;
                    break;
                case TrackObjectKind.Magnet:
                    MagnetRemaining = Config.MagnetDuration;
                    break;
                case TrackObjectKind.Propeller:
                    PropellerRemaining = Config.PropellerDuration;
                    break;
                default: return;
            }
            Events.Add(new WorldEvent
            {
                Type = WorldEventType.Collected, Kind = o.Kind, Lane = o.Lane ?? Lane.Center,
                Height = o.Height, ObjectId = o.Id,
            });
        }

        /// <summary>지나간 오브젝트 제거. 람다 없이 제자리 압축(프레임당 할당 없음).</summary>
        private void DespawnPassed()
        {
            double limit = Distance + Config.DespawnDepth * Config.ViewDistance;
            int write = 0;
            for (int read = 0; read < Objects.Count; read++)
            {
                var o = Objects[read];
                if (o.Distance + o.Kind.Length() < limit) continue;
                Objects[write++] = o;
            }
            if (write < Objects.Count) Objects.RemoveRange(write, Objects.Count - write);
        }

        /// <summary>테스트 전용.</summary>
        internal void ForceDefeat() { Hearts = 0; IsDefeated = true; }
    }
}
