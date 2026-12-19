// Penguin Dash 네이티브 플러그인 (iOS 전용, Unity가 Xcode 프로젝트에 자동 포함): 햅틱 + 오디오 세션.
// 생성기를 스타일별로 한 번 만들어 재사용합니다. ARC/비ARC 어느 쪽으로 컴파일돼도 안전하게 static으로 붙잡아 둡니다.
#import <UIKit/UIKit.h>
#import <AVFoundation/AVFoundation.h>

static UIImpactFeedbackGenerator *pdImpact[5];
static UINotificationFeedbackGenerator *pdNotify;

extern "C" {

void PD_Impact(int style)
{
    if (style < 0 || style > 4) return;
    if (pdImpact[style] == nil) {
        pdImpact[style] = [[UIImpactFeedbackGenerator alloc] initWithStyle:(UIImpactFeedbackStyle)style];
    }
    [pdImpact[style] impactOccurred];
    [pdImpact[style] prepare];
}

void PD_Notify(int type)
{
    if (pdNotify == nil) {
        pdNotify = [[UINotificationFeedbackGenerator alloc] init];
    }
    [pdNotify notificationOccurred:(UINotificationFeedbackType)type];
    [pdNotify prepare];
}

// sound-guide §1.2: Ambient + MixWithOthers
//  - 하드웨어 무음 스위치를 켜면 게임 소리가 꺼짐
//  - Apple Music·Spotify 등 다른 앱 음악을 끊지 않고 같이 재생
void PD_SetAmbientAudioSession(void)
{
    AVAudioSession *session = [AVAudioSession sharedInstance];
    NSError *error = nil;
    [session setCategory:AVAudioSessionCategoryAmbient
                    mode:AVAudioSessionModeDefault
                 options:AVAudioSessionCategoryOptionMixWithOthers
                   error:&error];
    if (error != nil) { NSLog(@"[PenguinDash] setCategory failed: %@", error); }
    [session setActive:YES error:nil];
}

}
