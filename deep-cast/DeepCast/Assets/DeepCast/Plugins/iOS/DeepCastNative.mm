// Deep Cast 네이티브 플러그인 (iOS 전용, Unity가 Xcode 프로젝트에 자동 포함)
// 1) 이벤트 햅틱: UIImpactFeedbackGenerator / UINotificationFeedbackGenerator
// 2) 파이트 텐션 연속 진동: Core Haptics 연속 이벤트 + 강도·샤프니스 실시간 조절 (DC-15)
// 3) 오디오 세션: Ambient + MixWithOthers (무음 스위치 존중, 다른 앱 음악 유지)
// 미지원 기기(Core Haptics 없음)는 연속 진동만 조용히 건너뜁니다.
#import <UIKit/UIKit.h>
#import <AVFoundation/AVFoundation.h>
#import <CoreHaptics/CoreHaptics.h>

static UIImpactFeedbackGenerator *dcImpact[5];
static UINotificationFeedbackGenerator *dcNotify;
static CHHapticEngine *dcEngine API_AVAILABLE(ios(13.0));
static id<CHHapticAdvancedPatternPlayer> dcPlayer API_AVAILABLE(ios(13.0));
static BOOL dcContinuousOn = NO;

extern "C" {

void DC_Impact(int style, float intensity)
{
    if (style < 0 || style > 4) return;
    if (dcImpact[style] == nil) dcImpact[style] = [[UIImpactFeedbackGenerator alloc] initWithStyle:(UIImpactFeedbackStyle)style];
    if (@available(iOS 13.0, *)) [dcImpact[style] impactOccurredWithIntensity:MAX(0.0f, MIN(1.0f, intensity))];
    else [dcImpact[style] impactOccurred];
    [dcImpact[style] prepare];
}

void DC_Notify(int type)
{
    if (dcNotify == nil) dcNotify = [[UINotificationFeedbackGenerator alloc] init];
    [dcNotify notificationOccurred:(UINotificationFeedbackType)type];
    [dcNotify prepare];
}

static BOOL DC_EnsureEngine(void) API_AVAILABLE(ios(13.0))
{
    if (!CHHapticEngine.capabilitiesForHardware.supportsHaptics) return NO;
    if (dcEngine != nil) return YES;
    NSError *err = nil;
    dcEngine = [[CHHapticEngine alloc] initAndReturnError:&err];
    if (err != nil || dcEngine == nil) { dcEngine = nil; return NO; }
    dcEngine.playsHapticsOnly = YES;
    dcEngine.resetHandler = ^{ dcPlayer = nil; dcContinuousOn = NO; [dcEngine startAndReturnError:nil]; };
    dcEngine.stoppedHandler = ^(CHHapticEngineStoppedReason reason) { dcPlayer = nil; dcContinuousOn = NO; };
    [dcEngine startAndReturnError:&err];
    return err == nil;
}

// 연속 진동 시작 (30초짜리 연속 이벤트를 깔고 파라미터로 세기 조절, 끊기면 다시 시작)
void DC_ContinuousStart(void)
{
    if (@available(iOS 13.0, *))
    {
        if (!DC_EnsureEngine()) return;
        if (dcPlayer != nil && dcContinuousOn) return;
        NSError *err = nil;
        CHHapticEventParameter *i = [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticIntensity value:1.0];
        CHHapticEventParameter *s = [[CHHapticEventParameter alloc] initWithParameterID:CHHapticEventParameterIDHapticSharpness value:0.5];
        CHHapticEvent *ev = [[CHHapticEvent alloc] initWithEventType:CHHapticEventTypeHapticContinuous parameters:@[i, s] relativeTime:0 duration:30];
        CHHapticPattern *pattern = [[CHHapticPattern alloc] initWithEvents:@[ev] parameters:@[] error:&err];
        if (err != nil) return;
        dcPlayer = [dcEngine createAdvancedPlayerWithPattern:pattern error:&err];
        if (err != nil || dcPlayer == nil) { dcPlayer = nil; return; }
        dcPlayer.loopEnabled = YES;
        [dcPlayer startAtTime:CHHapticTimeImmediate error:&err];
        dcContinuousOn = (err == nil);
    }
}

void DC_ContinuousSet(float intensity, float sharpness)
{
    if (@available(iOS 13.0, *))
    {
        if (dcPlayer == nil || !dcContinuousOn) return;
        CHHapticDynamicParameter *i = [[CHHapticDynamicParameter alloc] initWithParameterID:CHHapticDynamicParameterIDHapticIntensityControl value:MAX(0.0f, MIN(1.0f, intensity)) relativeTime:0];
        CHHapticDynamicParameter *s = [[CHHapticDynamicParameter alloc] initWithParameterID:CHHapticDynamicParameterIDHapticSharpnessControl value:MAX(-1.0f, MIN(1.0f, sharpness)) relativeTime:0];
        [dcPlayer sendParameters:@[i, s] atTime:CHHapticTimeImmediate error:nil];
    }
}

void DC_ContinuousStop(void)
{
    if (@available(iOS 13.0, *))
    {
        if (dcPlayer != nil) [dcPlayer stopAtTime:CHHapticTimeImmediate error:nil];
        dcPlayer = nil;
        dcContinuousOn = NO;
    }
}

void DC_SetAmbientAudioSession(void)
{
    AVAudioSession *session = [AVAudioSession sharedInstance];
    NSError *error = nil;
    [session setCategory:AVAudioSessionCategoryAmbient mode:AVAudioSessionModeDefault options:AVAudioSessionCategoryOptionMixWithOthers error:&error];
    if (error != nil) NSLog(@"[DeepCast] setCategory failed: %@", error);
    [session setActive:YES error:nil];
}

}
