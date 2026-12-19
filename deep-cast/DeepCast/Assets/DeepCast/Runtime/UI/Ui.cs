using System.Collections.Generic;
using UnityEngine;

namespace DeepCast.UI
{
    /// <summary>
    /// IMGUI 위에 얹은 작은 UI 도구. 좌표는 "pt"(iPhone 기준 390pt 폭)로 받고 픽셀로 바꿔 그려 글자가 흐려지지 않습니다.
    /// Safe Area 안쪽만 쓰므로 Dynamic Island·홈 인디케이터를 침범하지 않습니다.
    /// 버튼은 그릴 때 영역만 등록하고, 판정은 Update에서 <see cref="HitTest"/>로 합니다(화면 탭·꾹 누르기와 겹치지 않게).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Ui
    {
        public static float U { get; private set; } = 1;     // 1pt = U px
        public static Rect Safe { get; private set; }         // 픽셀, IMGUI 좌표(왼쪽 위 원점)
        public static float W => Safe.width / U;              // safe 폭 (pt)
        public static float H => Safe.height / U;             // safe 높이 (pt)

        private static Font _font;
        private static readonly Dictionary<int, GUIStyle> Styles = new Dictionary<int, GUIStyle>();
        private static readonly List<KeyValuePair<int, Rect>> Buttons = new List<KeyValuePair<int, Rect>>(32);
        private static readonly List<KeyValuePair<int, Rect>> ButtonsBack = new List<KeyValuePair<int, Rect>>(32);
        private static float _lastU = -1;
        private static readonly GUIContent Content = new GUIContent();

        public static readonly Color Gold = new Color(1f, 0.78f, 0.3f);
        public static readonly Color Panel = new Color(0.05f, 0.06f, 0.1f, 0.72f);
        public static readonly Color PanelLight = new Color(1f, 1f, 1f, 0.14f);
        public static readonly Color Teal = new Color(0.35f, 0.95f, 0.85f);
        public static readonly Color Red = new Color(1f, 0.32f, 0.3f);
        public static readonly Color Paper = new Color(0.96f, 0.93f, 0.85f);

        /// <summary>프레임마다(OnGUI 처음) 호출: Safe Area·배율 계산, 지난 프레임 버튼 목록 교체.</summary>
        public static void Begin()
        {
            var sa = Screen.safeArea;
            Safe = new Rect(sa.x, Screen.height - sa.yMax, sa.width, sa.height);
            U = Mathf.Min(Safe.width / 390f, Safe.height / 780f);
            if (Mathf.Abs(U - _lastU) > 0.001f) { Styles.Clear(); _lastU = U; }
            if (Event.current.type == EventType.Repaint) Buttons.Clear();
        }

        /// <summary>OnGUI 끝: 이번 Repaint에서 그린 버튼을 판정용으로 넘김</summary>
        public static void End()
        {
            if (Event.current.type != EventType.Repaint) return;
            ButtonsBack.Clear();
            ButtonsBack.AddRange(Buttons);
        }

        /// <summary>Update에서 Layout 없이도 쓸 수 있게 Safe·U만 계산</summary>
        public static void Measure()
        {
            var sa = Screen.safeArea;
            Safe = new Rect(sa.x, Screen.height - sa.yMax, sa.width, sa.height);
            U = Mathf.Min(Safe.width / 390f, Safe.height / 780f);
        }

        public static Rect Px(float x, float y, float w, float h) => new Rect(Safe.x + x * U, Safe.y + y * U, w * U, h * U);
        public static Rect Px(Rect pt) => Px(pt.x, pt.y, pt.width, pt.height);

        /// <summary>Input System 화면 좌표(왼쪽 아래 원점, px) → pt</summary>
        public static Vector2 ScreenToPt(Vector2 screen) => new Vector2((screen.x - Safe.x) / U, (Screen.height - screen.y - Safe.y) / U);

        /// <summary>월드 → pt (카메라 뒤면 false)</summary>
        public static bool WorldToPt(Camera cam, Vector3 world, out Vector2 pt)
        {
            var s = cam.WorldToScreenPoint(world);
            pt = ScreenToPt(new Vector2(s.x, s.y));
            return s.z > 0;
        }

        /// <summary>지난 프레임에 그린 버튼 중 pt 위치에 있는 것 (없으면 -1)</summary>
        public static int HitTest(Vector2 pt)
        {
            for (int i = ButtonsBack.Count - 1; i >= 0; i--)
            {
                var r = ButtonsBack[i].Value;
                if (r.Contains(pt)) return ButtonsBack[i].Key;
            }
            return -1;
        }

        public static void Font(Font f) => _font = f;

        public static GUIStyle Style(float pt, bool bold, TextAnchor anchor, bool wrap = false)
        {
            int key = ((int)(pt * 4) << 8) | ((bold ? 1 : 0) << 7) | ((wrap ? 1 : 0) << 6) | (int)anchor;
            if (Styles.TryGetValue(key, out var s)) return s;
            s = new GUIStyle
            {
                font = _font, fontSize = Mathf.Max(6, Mathf.RoundToInt(pt * U)), fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                alignment = anchor, wordWrap = wrap, richText = true, clipping = TextClipping.Overflow,
            };
            s.normal.textColor = Color.white;
            Styles[key] = s;
            return s;
        }

        // ── 그리기 ──

        public static void Box(Rect pt, Color c, float radiusPt = 12)
        {
            var r = Px(pt);
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, radiusPt * U);
        }

        public static void Outline(Rect pt, Color c, float widthPt, float radiusPt = 12)
        {
            var r = Px(pt);
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, widthPt * U, radiusPt * U);
        }

        public static void Circle(Vector2 centerPt, float radiusPt, Color c)
            => Box(new Rect(centerPt.x - radiusPt, centerPt.y - radiusPt, radiusPt * 2, radiusPt * 2), c, radiusPt);

        public static void Ring(Vector2 centerPt, float radiusPt, float widthPt, Color c)
            => Outline(new Rect(centerPt.x - radiusPt, centerPt.y - radiusPt, radiusPt * 2, radiusPt * 2), c, widthPt, radiusPt);

        public static void Tex(Rect pt, Texture t, Color c, ScaleMode mode = ScaleMode.ScaleToFit, Rect? uv = null)
        {
            var r = Px(pt);
            var prev = GUI.color;
            GUI.color = c;
            if (uv.HasValue) GUI.DrawTextureWithTexCoords(r, t, uv.Value);
            else GUI.DrawTexture(r, t, mode);
            GUI.color = prev;
        }

        public static void Text(Rect pt, string s, float size, Color c, TextAnchor a = TextAnchor.MiddleLeft, bool bold = false, bool shadow = true, bool wrap = false)
        {
            var st = Style(size, bold, a, wrap);
            var r = Px(pt);
            Content.text = s;
            if (shadow)
            {
                st.normal.textColor = new Color(0, 0, 0, 0.55f * c.a);
                var sr = r; sr.x += 1.2f * U; sr.y += 1.2f * U;
                GUI.Label(sr, Content, st);
            }
            st.normal.textColor = c;
            GUI.Label(r, Content, st);
        }

        public static void Chip(Rect pt, string s, Color bg, Color fg, float size = 12, bool bold = true)
        {
            Box(pt, bg, pt.height * 0.5f);
            Text(pt, s, size, fg, TextAnchor.MiddleCenter, bold, false);
        }

        /// <summary>버튼 영역 등록 + 그리기. 눌림 판정은 게임이 HitTest로.</summary>
        public static void Button(int id, Rect pt, string label, Color bg, Color fg, float size = 16, float radius = -1, bool pressed = false)
        {
            if (Event.current.type == EventType.Repaint) Buttons.Add(new KeyValuePair<int, Rect>(id, pt));
            float rad = radius < 0 ? pt.height * 0.5f : radius;
            var c = pressed ? Color.Lerp(bg, Color.black, 0.25f) : bg;
            Box(pt, c, rad);
            Box(new Rect(pt.x, pt.y, pt.width, pt.height * 0.5f), new Color(1, 1, 1, 0.08f), rad);
            Text(pt, label, size, fg, TextAnchor.MiddleCenter, true, false, true);
        }

        /// <summary>드래그 등 버튼이 아닌 터치 영역만 등록</summary>
        public static void HitArea(int id, Rect pt)
        {
            if (Event.current.type == EventType.Repaint) Buttons.Add(new KeyValuePair<int, Rect>(id, pt));
        }

        public static void Bar(Rect pt, float value, Color fill, Color back)
        {
            Box(pt, back, pt.height * 0.5f);
            if (value > 0.001f) Box(new Rect(pt.x, pt.y, Mathf.Max(pt.height, pt.width * Mathf.Clamp01(value)), pt.height), fill, pt.height * 0.5f);
        }

        public static Color A(Color c, float a) { c.a *= a; return c; }
    }
}
