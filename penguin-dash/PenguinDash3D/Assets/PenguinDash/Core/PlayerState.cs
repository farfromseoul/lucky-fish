using System;
using System.Collections.Generic;

namespace PenguinDash.Core
{
    public enum PlayerInput { Left, Right, Jump, Slide }

    public enum PlayerAction { LaneChange, Jump, DoubleJump, Slide, Dive, Land }

    /// <summary>
    /// 좌우 조작 방식.
    /// Swipe: GDD §2 그대로 3레인 스와이프. 목표 레인으로 스프링 이동.
    /// Drag: 손가락을 따라 좌우 위치가 연속으로 움직이는 미세 조작(제안 기능, tasks.md 메모).
    /// 두 방식 모두 충돌 판정은 가장 가까운 레인 기준이라 GDD 판정 규칙은 그대로입니다.
    /// </summary>
    public enum SteeringMode { Swipe, Drag }

    /// <summary>펭귄 이동 상태 머신. 시간 단위 초, 높이 m, 좌우 위치는 레인 단위(-1..1).</summary>
    public sealed class PlayerState
    {
        public SteeringMode Steering = SteeringMode.Swipe;

        // 좌우
        /// <summary>스와이프 모드의 목표 레인.</summary>
        public Lane Lane { get; private set; } = Lane.Center;
        /// <summary>현재 좌우 위치(-1..1). 렌더와 충돌이 함께 씁니다.</summary>
        public double LateralX { get; private set; }
        /// <summary>좌우 속도(레인/초). 렌더가 몸 기울기에 씁니다.</summary>
        public double LateralVelocity { get; private set; }
        /// <summary>현재 목표 좌우 위치(-1..1).</summary>
        public double LateralTarget { get; private set; }
        public Lane CollisionLane => LaneUtil.Nearest(LateralX);

        // 수직
        public double Height { get; private set; }
        public double VerticalVelocity { get; private set; }
        public int AirJumpsUsed { get; private set; }
        public bool IsGrounded => Height <= 0 && VerticalVelocity <= 0;

        // 슬라이드
        public double SlideRemaining { get; private set; }
        public bool IsSliding => SlideRemaining > 0;
        private bool _slideOnLanding;

        // 입력 버퍼 (점프·슬라이드용. 좌우는 즉시 목표를 바꿔 버퍼가 필요 없음)
        public PlayerInput? BufferedInput { get; private set; }
        private double _bufferAge;

        /// <summary>
        /// 임계 감쇠 스프링 계수. 레인 이동 시간(GDD 0.10s) 안에 거리의 90%를 가도록 맞춥니다.
        /// 계단 응답 1-(1+wt)e^(-wt) = 0.9 → wt ≈ 3.89.
        /// </summary>
        public static double SpringOmega(double duration) => 3.89 / Math.Max(1e-4, duration);

        public void Handle(PlayerInput input, GameConfig config, List<PlayerAction> actions)
        {
            if (!Apply(input, config, actions))
            {
                BufferedInput = input;
                _bufferAge = 0;
            }
        }

        /// <summary>드래그 모드: 목표 좌우 위치를 직접 지정합니다(-1..1로 잘림).</summary>
        public void SetSteerTarget(double x)
        {
            LateralTarget = Math.Max(-1, Math.Min(1, x));
            Lane = LaneUtil.Nearest(LateralTarget);
        }

        /// <summary>자유 조향: 목표 위치를 속도(레인/초)만큼 옮깁니다(키보드 누르고 있기).</summary>
        public void Nudge(double laneUnitsPerSecond, double dt)
        {
            SetSteerTarget(LateralTarget + laneUnitsPerSecond * dt);
        }

        public void Step(double dt, GameConfig config, List<PlayerAction> actions)
        {
            // 좌우: 임계 감쇠 스프링의 정확해. 이동 중 목표가 바뀌어도 속도가 이어져 끊김이 없습니다.
            double duration = Steering == SteeringMode.Drag ? config.DragFollowDuration : config.LaneSwitchDuration;
            double w = SpringOmega(duration);
            double d = LateralX - LateralTarget;
            double e = Math.Exp(-w * dt);
            double temp = (LateralVelocity + w * d) * dt;
            LateralVelocity = (LateralVelocity - w * temp) * e;
            d = (d + temp) * e;
            LateralX = LateralTarget + d;
            if (Math.Abs(d) < 1e-4 && Math.Abs(LateralVelocity) < 1e-3)
            {
                LateralX = LateralTarget;
                LateralVelocity = 0;
            }

            // 수직
            if (Height > 0 || VerticalVelocity > 0)
            {
                VerticalVelocity -= config.Gravity * dt;
                Height += VerticalVelocity * dt;
                if (Height <= 0)
                {
                    Height = 0;
                    VerticalVelocity = 0;
                    AirJumpsUsed = 0;
                    actions.Add(PlayerAction.Land);
                    if (_slideOnLanding)
                    {
                        _slideOnLanding = false;
                        SlideRemaining = config.SlideDuration;
                        actions.Add(PlayerAction.Slide);
                    }
                }
            }

            if (SlideRemaining > 0) SlideRemaining = Math.Max(0, SlideRemaining - dt);

            if (BufferedInput is PlayerInput buffered)
            {
                _bufferAge += dt;
                if (Apply(buffered, config, actions)) BufferedInput = null;
                else if (_bufferAge > config.InputBufferDuration) BufferedInput = null;
            }
        }

        private bool Apply(PlayerInput input, GameConfig config, List<PlayerAction> actions)
        {
            switch (input)
            {
                case PlayerInput.Left:
                case PlayerInput.Right:
                {
                    // 이동 중에도 즉시 다음 레인으로 목표를 바꿉니다(연타가 씹히지 않음).
                    Lane? next = Lane.Shifted(input == PlayerInput.Left ? -1 : 1);
                    if (next == null) return true; // 트랙 끝: 무시
                    Lane = next.Value;
                    LateralTarget = Lane.Offset();
                    actions.Add(PlayerAction.LaneChange);
                    return true;
                }
                case PlayerInput.Jump:
                    if (IsGrounded)
                    {
                        SlideRemaining = 0;
                        VerticalVelocity = config.JumpVelocity;
                        Height = Math.Max(Height, 0.0001);
                        actions.Add(PlayerAction.Jump);
                        return true;
                    }
                    if (AirJumpsUsed < config.AirJumpCount)
                    {
                        AirJumpsUsed++;
                        VerticalVelocity = config.AirJumpVelocity;
                        _slideOnLanding = false;
                        actions.Add(PlayerAction.DoubleJump);
                        return true;
                    }
                    return false;
                case PlayerInput.Slide:
                    if (IsGrounded)
                    {
                        SlideRemaining = config.SlideDuration;
                        actions.Add(PlayerAction.Slide);
                        return true;
                    }
                    VerticalVelocity = -config.DiveVelocity;
                    _slideOnLanding = true;
                    actions.Add(PlayerAction.Dive);
                    return true;
            }
            return false;
        }
    }
}
