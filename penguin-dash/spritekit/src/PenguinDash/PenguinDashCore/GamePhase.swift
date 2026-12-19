/// 한 판의 최상위 진행 단계.
public enum GamePhase: Sendable, Equatable {
    /// 타이틀 / 출발 대기
    case ready
    /// 질주 중
    case running
    /// 일시정지 (사용자 버튼 또는 백그라운드 전환)
    case paused
    /// 게임오버 결과 표시 중
    case gameOver
}

/// 상태 머신에 들어오는 이벤트.
public enum GameEvent: Sendable, Equatable {
    /// 타이틀에서 1탭 출발
    case start
    case pause
    case resume
    /// 하트 0 또는 낙하
    case playerDefeated
    /// 결과 화면에서 원탭 리트라이 (타이틀을 거치지 않고 즉시 running)
    case retry
    /// 결과/일시정지에서 타이틀로
    case returnToTitle
}

/// 순수 함수형 상태 전이 테이블.
///
/// 허용되지 않은 전이는 `nil`을 반환하며 호출 측은 상태를 그대로 유지합니다
/// (예: 이미 게임오버인데 충돌 이벤트가 한 번 더 들어오는 경우).
public enum GameStateMachine {
    public static func transition(from phase: GamePhase, on event: GameEvent) -> GamePhase? {
        switch (phase, event) {
        case (.ready, .start):            return .running
        case (.running, .pause):          return .paused
        case (.running, .playerDefeated): return .gameOver
        case (.paused, .resume):          return .running
        case (.paused, .returnToTitle):   return .ready
        case (.gameOver, .retry):         return .running
        case (.gameOver, .returnToTitle): return .ready
        default:                          return nil
        }
    }
}
