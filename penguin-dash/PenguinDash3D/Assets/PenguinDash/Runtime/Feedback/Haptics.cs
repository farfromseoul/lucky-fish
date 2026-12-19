using System.Runtime.InteropServices;
using UnityEngine;

namespace PenguinDash.Feedback
{
    /// <summary>
    /// GDD §8 + sound-guide §2.1 햅틱 매핑. iOS 실기기에서는 Plugins/iOS/PenguinNative.mm(UIFeedbackGenerator)을 부르고,
    /// 에디터·시뮬레이터·기타 플랫폼에서는 아무것도 하지 않습니다(안전 폴백). ON/OFF는 PlayerPrefs에 저장.
    /// </summary>
    // 정적 캐시·설정은 앱 수명 동안 유지(도메인 리로드 시 초기화됨)
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Haptics
    {
        const string Pref = "pd.haptics";
        private static int _enabled = -1;

        public static bool Enabled
        {
            get
            {
                if (_enabled < 0) _enabled = PlayerPrefs.GetInt(Pref, 1);
                return _enabled == 1;
            }
            set
            {
                _enabled = value ? 1 : 0;
                PlayerPrefs.SetInt(Pref, _enabled);
            }
        }

        // UIImpactFeedbackStyle: light 0, medium 1, heavy 2, soft 3, rigid 4
        // UINotificationFeedbackType: success 0, warning 1, error 2
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void PD_Impact(int style);
        [DllImport("__Internal")] static extern void PD_Notify(int type);
        static void Impact(int s) { if (Enabled) PD_Impact(s); }
        static void Notify(int t) { if (Enabled) PD_Notify(t); }
#else
        static void Impact(int s) { }
        static void Notify(int t) { }
#endif

        public static void Soft() => Impact(3);     // 레인 이동, 1단 점프
        public static void Light() => Impact(0);    // 2단 점프, 젤리, 황금 멸치
        public static void Medium() => Impact(1);   // 슬라이드, 얼음별
        public static void Heavy() => Impact(2);    // 피버 발동, 장애물 파괴
        public static void Success() => Notify(0);  // 기지 돌파
        public static void Error() => Notify(2);    // 충돌
    }
}
