using System.Runtime.InteropServices;
using UnityEngine;

namespace DeepCast.Feedback
{
    /// <summary>
    /// DC-15 이벤트별 햅틱. iOS 실기기에서만 Plugins/iOS/DeepCastNative.mm을 부르고,
    /// 에디터·시뮬레이터·기타 플랫폼은 아무것도 하지 않습니다(안전 폴백). 설정에서 끌 수 있고 PlayerPrefs에 저장됩니다.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Haptics
    {
        const string Pref = "dc.haptics";
        private static int _enabled = -1;
        private static bool _continuous;
        private static float _lastI = -1, _lastS = -1;

        public static bool Enabled
        {
            get { if (_enabled < 0) _enabled = PlayerPrefs.GetInt(Pref, 1); return _enabled == 1; }
            set { _enabled = value ? 1 : 0; PlayerPrefs.SetInt(Pref, _enabled); if (!value) ContinuousStop(); }
        }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void DC_Impact(int style, float intensity);
        [DllImport("__Internal")] static extern void DC_Notify(int type);
        [DllImport("__Internal")] static extern void DC_ContinuousStart();
        [DllImport("__Internal")] static extern void DC_ContinuousSet(float intensity, float sharpness);
        [DllImport("__Internal")] static extern void DC_ContinuousStop();
        static void Impact(int s, float i) { if (Enabled) DC_Impact(s, i); }
        static void Notify(int t) { if (Enabled) DC_Notify(t); }
        static void CStart() => DC_ContinuousStart();
        static void CSet(float i, float s) => DC_ContinuousSet(i, s);
        static void CStop() => DC_ContinuousStop();
#else
        static void Impact(int s, float i) { }
        static void Notify(int t) { }
        static void CStart() { }
        static void CSet(float i, float s) { }
        static void CStop() { }
#endif
        // UIImpactFeedbackStyle: light 0, medium 1, heavy 2, soft 3, rigid 4 · Notification: success 0, warning 1, error 2

        public static void CastRelease() => Impact(3, 0.7f);
        public static void CastPerfect() => Impact(4, 1f);
        public static void CastGood() => Impact(1, 0.8f);
        public static void CastNormal() => Impact(3, 0.5f);
        public static void Splash() => Impact(3, 0.35f);
        public static void Nibble() => Impact(0, 0.45f);          // 예신: 약한 톡
        public static void MainBite() => Impact(2, 1f);           // 본신: 묵직
        public static void StrikeHit() => Impact(4, 1f);          // 챔질 성공
        public static void StrikeMiss() => Notify(1);
        public static void Dash() => Impact(2, 0.9f);
        public static void JumpEvent() => Impact(4, 1f);          // 바늘털이
        public static void SharkWarn() => Notify(1);              // 상어 경고
        public static void SharkTap() => Impact(0, 0.6f);
        public static void LineBreak() => Notify(2);
        public static void NetScoop() => Impact(1, 1f);
        public static void Reveal() => Notify(0);                 // 정체 공개
        public static void Register() => Impact(4, 0.9f);         // 도감 등록 도장
        public static void Ui() => Impact(0, 0.35f);

        /// <summary>파이트 텐션 연속 진동: 세기·샤프니스가 텐션에 비례. 0이면 멈춤.</summary>
        public static void FightTension(float tension, bool active)
        {
            if (!Enabled || !active)
            {
                if (_continuous) ContinuousStop();
                return;
            }
            if (!_continuous) { CStart(); _continuous = true; _lastI = _lastS = -1; }
            float i = Mathf.Clamp01(0.08f + tension * 0.7f);
            float s = Mathf.Clamp(-0.2f + tension * 0.9f, -1, 1);
            if (Mathf.Abs(i - _lastI) > 0.03f || Mathf.Abs(s - _lastS) > 0.05f) { CSet(i, s); _lastI = i; _lastS = s; }
        }

        public static void ContinuousStop()
        {
            if (!_continuous) return;
            CStop();
            _continuous = false;
        }
    }
}
