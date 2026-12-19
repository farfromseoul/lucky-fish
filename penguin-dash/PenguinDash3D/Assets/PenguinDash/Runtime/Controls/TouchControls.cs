using PenguinDash.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using PlayerInput = PenguinDash.Core.PlayerInput; // Input System에도 PlayerInput이 있어 이름을 고정

namespace PenguinDash.Controls
{
    /// <summary>
    /// 한 손 엄지 조작 (Input System 패키지의 Pointer: iPhone에서는 터치, 에디터에서는 마우스).
    ///
    /// 끊김을 줄이는 세 가지:
    /// 1) 스와이프를 손을 뗄 때가 아니라 "움직이는 도중" 임계값을 넘는 순간 인식 → 반응 지연 최소.
    /// 2) 인식 후 기준점을 현재 위치로 옮겨, 손을 떼지 않고 좌→좌, 좌→우를 이어서 그을 수 있음.
    /// 3) 드래그 모드는 손가락 x 이동을 좌우 위치로 바로 매핑(코어 스프링이 0.08s로 따라감).
    /// 에디터 키보드: ←/→/A/D 레인, ↑/W/Space 점프, ↓/S 슬라이드.
    /// </summary>
    public sealed class TouchControls
    {
        public SteeringMode Mode = SteeringMode.Drag;

        /// <summary>스와이프 인식 임계값(pt). SpriteKit M1과 같은 22pt.</summary>
        const float SwipePoints = 22f;
        /// <summary>드래그 모드: 화면 폭의 이 비율만큼 밀면 트랙 끝에서 끝(-1 → +1)까지 이동.</summary>
        const float DragFullTrackScreenRatio = 0.5f;

        private bool _down;
        private Vector2 _anchor, _start;
        private float _downTime;
        private bool _verticalUsed, _moved;
        private double _dragOriginX;

        public bool TapReleased { get; private set; }

        float PointsToPixels(float pt)
        {
            float dpi = Screen.dpi > 0 ? Screen.dpi : 326f;
            return pt * dpi / 163f;
        }

        /// <summary>매 프레임 호출. 게임 중이면 세션에 입력을 보냅니다.</summary>
        public void Poll(GameSession session, bool running)
        {
            TapReleased = false;
            PollKeyboard(session, running);

            var pointer = Pointer.current;
            if (pointer == null) return;
            bool pressed = pointer.press.isPressed;
            Vector2 pos = pointer.position.ReadValue();
            float threshold = PointsToPixels(SwipePoints);

            if (pressed && !_down)
            {
                _down = true;
                _anchor = _start = pos;
                _downTime = Time.unscaledTime;
                _verticalUsed = false;
                _moved = false;
                _dragOriginX = session.World.Player.LateralTarget;
            }
            else if (!pressed && _down)
            {
                _down = false;
                if (!_moved && Time.unscaledTime - _downTime < 0.35f) TapReleased = true;
                return;
            }
            if (!_down) return;

            if ((pos - _start).sqrMagnitude > threshold * threshold * 0.25f) _moved = true;
            if (!running) return;

            Vector2 d = pos - _anchor;

            if (Mode == SteeringMode.Drag)
            {
                // 좌우: 시작점 대비 x 이동량을 그대로 목표 위치로
                float full = Screen.width * DragFullTrackScreenRatio;
                double target = _dragOriginX + (pos.x - _start.x) / full * 2.0;
                session.SetSteerTarget(target);
                // 위/아래 스와이프는 세로가 확실히 우세할 때만
                if (!_verticalUsed && Mathf.Abs(d.y) > threshold && Mathf.Abs(d.y) > Mathf.Abs(d.x) * 1.5f)
                {
                    session.Handle(d.y > 0 ? PlayerInput.Jump : PlayerInput.Slide);
                    _verticalUsed = true;
                }
                if (Mathf.Abs(d.x) > Mathf.Abs(d.y) * 2f) _anchor.y = pos.y; // 가로로 미는 중에는 세로 기준 갱신
                return;
            }

            // 스와이프 모드
            if (Mathf.Abs(d.x) > threshold && Mathf.Abs(d.x) > Mathf.Abs(d.y))
            {
                session.Handle(d.x < 0 ? PlayerInput.Left : PlayerInput.Right);
                _anchor = pos; // 손을 떼지 않고 이어서 다음 레인으로
            }
            else if (!_verticalUsed && Mathf.Abs(d.y) > threshold && Mathf.Abs(d.y) > Mathf.Abs(d.x))
            {
                session.Handle(d.y > 0 ? PlayerInput.Jump : PlayerInput.Slide);
                _verticalUsed = true; // 한 번 누른 동안 세로 입력은 1회 (2단 점프는 다시 그어서)
                _anchor = pos;
            }
        }

        private void PollKeyboard(GameSession session, bool running)
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.enterKey.wasPressedThisFrame) TapReleased = true;
            if (!running) return;
            if (Mode == SteeringMode.Drag)
            {
                // 자유 조향: 누르고 있는 동안 부드럽게 계속 이동
                float dir = 0f;
                if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) dir -= 1f;
                if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) dir += 1f;
                if (dir != 0f) session.NudgeSteer(dir, Time.unscaledDeltaTime);
            }
            else if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) session.Handle(PlayerInput.Left);
            if (Mode == SteeringMode.Swipe && (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)) session.Handle(PlayerInput.Right);
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) session.Handle(PlayerInput.Jump);
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) session.Handle(PlayerInput.Slide);
        }

        public void Cancel() => _down = false;
    }
}
