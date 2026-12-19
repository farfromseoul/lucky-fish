using PenguinDash.Core;
using UnityEngine;

namespace PenguinDash.UI
{
    public enum HudButton { None, ToggleSteering, ToggleBgm, ToggleSfx, ToggleHaptics, Pause, ToTitle }

    /// <summary>타이틀 설정 토글 상태 (sound-guide §1.2: BGM·SFX·햅틱 개별).</summary>
    public struct HudSettings
    {
        public bool Bgm, Sfx, Haptics;
    }

    /// <summary>
    /// v0 HUD (IMGUI로 코드만으로 그림). Safe Area 안쪽에만 배치해 Dynamic Island를 피합니다.
    /// 버튼 판정은 Update에서 <see cref="HitTest"/>로 직접 해서, 화면 탭(출발·리트라이)과 겹치지 않게 합니다.
    /// 정식 UI(UI Toolkit, 상점·도감)는 M3에서 교체 예정.
    /// </summary>
    public sealed class GameHud
    {
        private Texture2D _heart, _panel, _pill;
        private GUIStyle _title, _big, _mid, _small, _center, _dist, _item;
        private Texture2D _bar;
        private Font _font;

        private Rect _safe;
        private Rect _steerBtn, _bgmBtn, _sfxBtn, _hapticBtn, _pauseBtn, _titleBtn;

        private string _banner;
        private float _bannerUntil;
        private float _scorePunch;
        private int _lastScore;

        public void ShowBanner(string text, float now)
        {
            _banner = text;
            _bannerUntil = now + 1.8f;
        }

        private float U => Mathf.Min(_safe.width / 390f, _safe.height / 760f); // 1 = iPhone 기준 pt

        /// <summary>현재 화면 크기·Safe Area로 버튼 영역 계산. Update와 OnGUI 모두 부릅니다.</summary>
        public void Layout(GamePhase phase)
        {
            var sa = Screen.safeArea;
            _safe = new Rect(sa.x, Screen.height - sa.yMax, sa.width, sa.height);
            float u = U;
            float bw = 170 * u, bh = 46 * u, gap = 10 * u;
            float by = _safe.yMax - bh - 28 * u;
            float sw = (340 * u - gap * 2) / 3f;
            float sx = _safe.center.x - 170 * u;
            _bgmBtn = new Rect(sx, by, sw, bh);
            _sfxBtn = new Rect(sx + sw + gap, by, sw, bh);
            _hapticBtn = new Rect(sx + (sw + gap) * 2, by, sw, bh);
            _steerBtn = new Rect(sx, by - bh - gap, 340 * u, bh);
            _pauseBtn = new Rect(_safe.xMax - 56 * u, _safe.y + 64 * u, 44 * u, 44 * u);
            _titleBtn = new Rect(_safe.center.x - bw / 2, _safe.center.y + 150 * u, bw, bh);
        }

        /// <param name="screenPos">Input System 좌표(왼쪽 아래 원점)</param>
        public HudButton HitTest(Vector2 screenPos, GamePhase phase)
        {
            var p = new Vector2(screenPos.x, Screen.height - screenPos.y);
            switch (phase)
            {
                case GamePhase.Ready:
                    if (_steerBtn.Contains(p)) return HudButton.ToggleSteering;
                    if (_bgmBtn.Contains(p)) return HudButton.ToggleBgm;
                    if (_sfxBtn.Contains(p)) return HudButton.ToggleSfx;
                    if (_hapticBtn.Contains(p)) return HudButton.ToggleHaptics;
                    break;
                case GamePhase.Running:
                    if (_pauseBtn.Contains(p)) return HudButton.Pause;
                    break;
                case GamePhase.Paused:
                case GamePhase.GameOver:
                    if (_titleBtn.Contains(p)) return HudButton.ToTitle;
                    break;
            }
            return HudButton.None;
        }

        private void EnsureStyles()
        {
            if (_title != null) return;
            _font = Font.CreateDynamicFontFromOSFont(new[] { "Apple SD Gothic Neo", "AppleSDGothicNeo-Bold", "Helvetica Neue", "Arial" }, 32);
            _heart = MakeHeart(64);
            _panel = Solid(new Color(0.08f, 0.1f, 0.25f, 0.55f));
            _pill = Solid(new Color(1f, 1f, 1f, 0.22f));
            GUIStyle S(int size, FontStyle fs, TextAnchor a) => new GUIStyle
            {
                font = _font, fontSize = size, fontStyle = fs, alignment = a, richText = true,
                normal = { textColor = Color.white }, wordWrap = true,
            };
            _title = S(52, FontStyle.Bold, TextAnchor.MiddleCenter);
            _big = S(34, FontStyle.Bold, TextAnchor.MiddleRight);
            _mid = S(22, FontStyle.Bold, TextAnchor.MiddleCenter);
            _small = S(16, FontStyle.Normal, TextAnchor.MiddleCenter);
            _center = S(26, FontStyle.Bold, TextAnchor.MiddleCenter);
            _dist = S(18, FontStyle.Bold, TextAnchor.MiddleRight);
            _item = S(15, FontStyle.Bold, TextAnchor.MiddleCenter);
            _bar = Solid(Color.white);
        }

        public void Draw(GameSession s, SteeringMode steering, HudSettings settings, float now, float gameOverAge)
        {
            EnsureStyles();
            Layout(s.Phase);
            float u = U;
            Scale(u);
            var w = s.World;

            switch (s.Phase)
            {
                case GamePhase.Ready:
                    Shadowed(new Rect(_safe.x, _safe.y + 120 * u, _safe.width, 70 * u), "<color=#FFFFFF>PENGUIN</color> <color=#FFE07A>DASH</color>", _title);
                    Shadowed(new Rect(_safe.x, _safe.y + 185 * u, _safe.width, 30 * u), "남극 대시", _mid);
                    float pulse = 0.6f + 0.4f * Mathf.Sin(now * 4f);
                    GUI.color = new Color(1, 1, 1, pulse);
                    Shadowed(new Rect(_safe.x, _safe.center.y + 40 * u, _safe.width, 40 * u), "화면을 탭해서 출발!", _center);
                    GUI.color = Color.white;
                    string hint = steering == SteeringMode.Swipe
                        ? "좌우 스와이프: 레인 이동 · 위: 점프(공중 한 번 더) · 아래: 슬라이드"
                        : "손가락을 댄 채 좌우로 밀기: 미세 조향 · 위: 점프 · 아래: 슬라이드";
                    Shadowed(new Rect(_safe.x + 24 * u, _steerBtn.y - 64 * u, _safe.width - 48 * u, 56 * u), hint, _small);
                    Button(_steerBtn, steering == SteeringMode.Swipe ? "조작: 스와이프 (탭해서 바꾸기)" : "조작: 드래그 미세 조향 (탭해서 바꾸기)");
                    Button(_bgmBtn, settings.Bgm ? "음악 켬" : "음악 끔");
                    Button(_sfxBtn, settings.Sfx ? "효과음 켬" : "효과음 끔");
                    Button(_hapticBtn, settings.Haptics ? "진동 켬" : "진동 끔");
                    break;

                case GamePhase.Running:
                case GamePhase.Paused:
                    DrawRunningHud(w, now, u);
                    if (s.Phase == GamePhase.Running) Button(_pauseBtn, "II");
                    else
                    {
                        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _panel);
                        Shadowed(new Rect(_safe.x, _safe.center.y - 60 * u, _safe.width, 60 * u), "일시정지", _title);
                        Shadowed(new Rect(_safe.x, _safe.center.y + 20 * u, _safe.width, 40 * u), "탭해서 계속", _center);
                        Button(_titleBtn, "타이틀로");
                    }
                    break;

                case GamePhase.GameOver:
                    DrawRunningHud(w, now, u);
                    var card = new Rect(_safe.center.x - 150 * u, _safe.center.y - 170 * u, 300 * u, 300 * u);
                    GUI.DrawTexture(card, _panel);
                    Shadowed(new Rect(card.x, card.y + 18 * u, card.width, 50 * u), "게임 오버", _title);
                    Shadowed(new Rect(card.x, card.y + 90 * u, card.width, 40 * u), $"<size={(int)(44 * u)}>{w.Score:N0}</size>", _mid);
                    Shadowed(new Rect(card.x, card.y + 140 * u, card.width, 30 * u), $"거리 {w.Distance:0}m", _mid);
                    Shadowed(new Rect(card.x, card.y + 175 * u, card.width, 30 * u), $"생선 젤리 {w.JelliesCollected} · 황금 멸치 {w.Coins}", _small);
                    if (gameOverAge > 0.35f)
                    {
                        GUI.color = new Color(1, 1, 1, 0.6f + 0.4f * Mathf.Sin(now * 5f));
                        Shadowed(new Rect(card.x, card.y + 225 * u, card.width, 40 * u), "탭해서 다시 달리기", _center);
                        GUI.color = Color.white;
                    }
                    Button(_titleBtn, "타이틀로");
                    break;
            }

            if (_banner != null && now < _bannerUntil)
            {
                float a = Mathf.Clamp01((_bannerUntil - now) / 0.4f);
                GUI.color = new Color(1, 1, 1, a);
                Shadowed(new Rect(_safe.x, _safe.y + 150 * u, _safe.width, 50 * u), _banner, _title);
                GUI.color = Color.white;
            }
        }

        private void DrawRunningHud(GameWorld w, float now, float u)
        {
            // 하트 (왼쪽 위)
            float hs = 34 * u;
            for (int i = 0; i < w.Config.BaseHearts; i++)
            {
                GUI.color = i < w.Hearts ? new Color(1f, 0.32f, 0.45f) : new Color(1, 1, 1, 0.25f);
                GUI.DrawTexture(new Rect(_safe.x + 16 * u + i * (hs + 6 * u), _safe.y + 14 * u, hs, hs), _heart);
            }
            GUI.color = Color.white;

            // 점수 (오른쪽 위, 오를 때 살짝 튐)
            if (w.Score != _lastScore) { _scorePunch = 1f; _lastScore = w.Score; }
            _scorePunch = Mathf.MoveTowards(_scorePunch, 0, Time.unscaledDeltaTime * 6f);
            int size = (int)(34 * u * (1f + _scorePunch * 0.18f));
            Shadowed(new Rect(_safe.xMax - 216 * u, _safe.y + 8 * u, 200 * u, 44 * u), $"<size={size}>{w.Score:N0}</size>", _big);
            // 아이템 남은 시간 (하트 아래)
            float iy = _safe.y + 54 * u;
            ItemTimer(ref iy, u, "가속", w.BoostRemaining, new Color(0.4f, 0.95f, 1f));
            ItemTimer(ref iy, u, "자석", w.MagnetRemaining, new Color(1f, 0.45f, 0.55f));
            ItemTimer(ref iy, u, "비행", w.PropellerRemaining, new Color(1f, 0.85f, 0.35f));

            _dist.fontSize = (int)(18 * u);
            Shadowed(new Rect(_safe.xMax - 216 * u, _safe.y + 44 * u, 140 * u, 24 * u), $"{w.Distance:0}m", _dist);
        }

        private void ItemTimer(ref float y, float u, string label, double remaining, Color color)
        {
            if (remaining <= 0) return;
            var r = new Rect(_safe.x + 16 * u, y, 120 * u, 26 * u);
            GUI.DrawTexture(r, _pill);
            GUI.color = color;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01((float)remaining / 6f), 4 * u), _bar);
            GUI.color = Color.white;
            _item.fontSize = (int)(15 * u);
            Shadowed(r, $"{label} {remaining:0.0}", _item);
            y += 30 * u;
        }

        private void Button(Rect r, string label)
        {
            GUI.DrawTexture(r, _pill);
            Shadowed(r, label, _mid);
        }

        private static void Shadowed(Rect r, string text, GUIStyle style)
        {
            var c = GUI.color;
            GUI.color = new Color(0.05f, 0.08f, 0.25f, 0.45f * c.a);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), StripColor(text), style);
            GUI.color = c;
            GUI.Label(r, text, style);
        }

        private static string StripColor(string s)
        {
            if (s.IndexOf("<color", System.StringComparison.Ordinal) < 0) return s;
            return System.Text.RegularExpressions.Regex.Replace(s, "</?color[^>]*>", "");
        }

        private void Scale(float u)
        {
            _title.fontSize = (int)(46 * u);
            _big.fontSize = (int)(34 * u);
            _mid.fontSize = (int)(20 * u);
            _small.fontSize = (int)(14 * u);
            _center.fontSize = (int)(24 * u);
        }

        private static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        /// <summary>하트 모양 텍스처: (x²+y²-1)³ - x²y³ ≤ 0.</summary>
        private static Texture2D MakeHeart(int n)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            var px = new Color32[n * n];
            for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float x = (i + 0.5f) / n * 2.6f - 1.3f;
                float y = (j + 0.5f) / n * 2.6f - 1.25f;
                float f = Mathf.Pow(x * x + y * y - 1, 3) - x * x * y * y * y;
                float a = Mathf.Clamp01(-f * 18f);
                px[j * n + i] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }
    }
}
