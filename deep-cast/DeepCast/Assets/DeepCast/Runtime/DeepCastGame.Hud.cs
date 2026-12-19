using DeepCast.Core;
using DeepCast.UI;
using UnityEngine;

namespace DeepCast
{
    /// <summary>화면(IMGUI). 좌표는 전부 Safe Area 기준 pt (390×780 기준 배율).</summary>
    public sealed partial class DeepCastGame
    {
        private readonly SonarBlip[] _blips = new SonarBlip[12];
        private System.Func<int, bool> _learned;
        private static readonly Color Ink = new Color(0.12f, 0.1f, 0.09f);
        private static readonly Color Dim = new Color(1, 1, 1, 0.62f);

        private float W => Ui.W;
        private float H => Ui.H;
        private Rect SonarRect => new Rect(W - 150, 104, 140, 178);

        private void OnGUI()
        {
            Ui.Begin();
            switch (_screen)
            {
                case Screen2.Map: DrawMap(); break;
                case Screen2.Trip: DrawTrip(); break;
                case Screen2.Dex: DrawDex(); break;
                case Screen2.Upgrade: DrawUpgrade(); break;
            }
            DrawBanner();
            Ui.End();
        }

        private bool Pressed(Btn b) => _down && _downButton == (int)b;

        private void Btn_(Btn b, Rect r, string label, Color bg, Color fg, float size = 16, float radius = -1)
            => Ui.Button((int)b, r, label, bg, fg, size, radius, Pressed(b));

        // ───────────── 지도 ─────────────

        private void DrawMap()
        {
            Ui.Box(new Rect(-40, -80, W + 80, H + 160), new Color(0.02f, 0.03f, 0.06f, 0.35f), 0);
            Ui.Text(new Rect(18, 10, 260, 34), "DEEP CAST", 28, Ui.Gold, TextAnchor.MiddleLeft, true);
            Ui.Text(new Rect(18, 40, 300, 18), "해질녘 찌낚시 · 수도권 낚시터", 12, Dim);
            Ui.Chip(new Rect(W - 128, 14, 116, 26), _profile.Gold.ToString("N0") + " G", Ui.Panel, Ui.Gold, 13);
            Ui.Chip(new Rect(W - 128, 44, 116, 22), "미끼 티켓 " + _profile.BaitTickets, Ui.Panel, Color.white, 11);

            // 지도
            float mh = Mathf.Min(300, H * 0.38f), mw = mh * MapArt.Aspect;
            var map = new Rect((W - mw) * 0.5f, 74, mw, mh);
            Ui.Box(new Rect(map.x - 8, map.y - 6, map.width + 16, map.height + 12), new Color(0.03f, 0.12f, 0.16f, 0.82f), 18);
            Ui.Tex(map, MapArt.Texture, Color.white, ScaleMode.StretchToFill);
            for (int i = 0; i < Catalog.Spots.Length; i++)
            {
                var sp = Catalog.Spots[i];
                var c = new Vector2(map.x + (float)sp.MapX * map.width, map.y + (float)sp.MapY * map.height);
                bool sel = i == _mapSel, open = _profile.IsUnlocked(sp);
                float r = sel ? 9 + Mathf.Sin(_time * 5) * 1.5f : 6;
                if (sel) Ui.Ring(c, r + 6, 2, Ui.A(Ui.Gold, 0.7f));
                Ui.Circle(c, r, !sp.Ready ? new Color(0.6f, 0.6f, 0.6f, 0.8f) : open ? (sp.Water == Water.Salt ? new Color(0.4f, 0.75f, 1f) : Ui.Teal) : new Color(1f, 0.6f, 0.4f));
                Ui.HitArea((int)Btn.Spot0 + i, new Rect(c.x - 18, c.y - 18, 36, 36));
                if (sel || sp.Ready) Ui.Text(new Rect(c.x + 10, c.y - 9, 90, 18), sp.Name, sel ? 12 : 10, sel ? Color.white : Dim, TextAnchor.MiddleLeft, sel);
            }

            // 낚시터 카드
            var spot = Catalog.Spots[_mapSel];
            float cy = map.yMax + 18, ch = H - cy - 78;
            var card = new Rect(14, cy, W - 28, ch);
            Ui.Box(card, Ui.Panel, 18);
            Ui.Text(new Rect(card.x + 16, cy + 10, card.width - 32, 26), spot.Name, 20, Color.white, TextAnchor.MiddleLeft, true);
            Ui.Text(new Rect(card.x + 16, cy + 36, card.width - 32, 18), spot.Region + " · " + spot.Kind + " · 수심 " + spot.DepthMin.ToString("0") + "~" + spot.DepthMax.ToString("0") + "m", 11, Dim);
            string timeTxt = spot.Time == TimeOfDay.Night ? "밤낚시 · 메기·장어 ↑ · 야경 ×" + spot.NightGoldBonus.ToString("0.0") : spot.Time == TimeOfDay.Dusk ? "해질녘 · 입질 ↑" : "낮";
            Ui.Chip(new Rect(card.x + 16, cy + 58, 190, 22), timeTxt, new Color(1f, 0.6f, 0.3f, 0.25f), Ui.Gold, 11);
            if (spot.SharkChance > 0) Ui.Chip(new Rect(card.x + 212, cy + 58, 90, 22), "상어 주의", new Color(1, 0.3f, 0.3f, 0.25f), Ui.Red, 11);
            Ui.Text(new Rect(card.x + 16, cy + 84, card.width - 32, 34), spot.Feature ?? "", 12, Color.white, TextAnchor.UpperLeft, false, true, true);

            // 출현 어종 아이콘
            float iy = cy + 122, isz = Mathf.Min(62, (card.width - 32) / 5f);
            int n = spot.Ready ? spot.Fish.Length : spot.PreviewNames.Length;
            for (int k = 0; k < n && k < 10; k++)
            {
                float ix = card.x + 16 + (k % 5) * isz, iyy = iy + (k / 5) * (isz + 14);
                if (iyy + isz > card.yMax - 4) break;
                Ui.Box(new Rect(ix + 2, iyy, isz - 4, isz - 8), Ui.PanelLight, 10);
                if (spot.Ready)
                {
                    var s = Catalog.Get(spot.Fish[k].SpeciesId);
                    int si = Catalog.IndexOf(s);
                    bool reg = _profile.IsRegistered(si);
                    if (_icons.Color != null) Ui.Tex(new Rect(ix + 4, iyy + 2, isz - 8, isz - 16), reg ? (Texture)_icons.Color : _icons.Ink, reg ? Color.white : new Color(1, 1, 1, 0.5f), ScaleMode.ScaleToFit, _icons.Uv(si));
                    Ui.Text(new Rect(ix, iyy + isz - 12, isz, 14), reg ? s.Name : "???", 10, reg ? Color.white : Dim, TextAnchor.MiddleCenter);
                }
                else Ui.Text(new Rect(ix, iyy + isz - 12, isz, 14), spot.PreviewNames[k], 10, Dim, TextAnchor.MiddleCenter);
            }

            // 출발
            bool open2 = _profile.IsUnlocked(spot);
            string go = !spot.Ready ? "준비 중인 낚시터" : open2 ? "출발!  (미끼 " + C.BaitPerDay + " · 밑밥 " + C.ChumPerDay + ")" :
                spot.BoatLevel > _profile.Level(Gear.Boat) ? "보트 Lv." + spot.BoatLevel + " 필요" : "어군탐지기 Lv." + spot.FinderLevel + " 필요";
            Btn_(Btn.Depart, new Rect(14, H - 70, W - 28, 52), go, open2 ? Ui.Gold : new Color(0.3f, 0.3f, 0.35f, 0.9f), open2 ? Ink : Dim, 17);

            // 아래 메뉴
            float by = cy - 2;
            Btn_(Btn.ToDex, new Rect(W - 120, map.y + 4, 100, 30), "도감 " + _profile.RegisteredCount + "/" + Catalog.DexTotal, Ui.Panel, Color.white, 12);
            Btn_(Btn.ToUpgrade, new Rect(W - 120, map.y + 40, 100, 30), "장비", Ui.Panel, Color.white, 12);
            Btn_(Btn.ToggleSfx, new Rect(20, map.y + 4, 64, 26), PlayerPrefs.GetInt("dc.sfx", 1) == 1 ? "효과음 ON" : "효과음 OFF", Ui.Panel, Dim, 10);
            Btn_(Btn.ToggleBgm, new Rect(20, map.y + 34, 64, 26), PlayerPrefs.GetInt("dc.bgm", 1) == 1 ? "음악 ON" : "음악 OFF", Ui.Panel, Dim, 10);
            Btn_(Btn.ToggleHaptics, new Rect(20, map.y + 64, 64, 26), Feedback.Haptics.Enabled ? "진동 ON" : "진동 OFF", Ui.Panel, Dim, 10);
            _ = by;
        }

        // ───────────── 낚시 중 ─────────────

        private static string StepLabel(Phase p)
        {
            switch (p)
            {
                case Phase.Aim: case Phase.CastRing: case Phase.Flight: return "STEP 1  캐스팅";
                case Phase.Waiting: case Phase.Biting: case Phase.StrikeMiss: return "STEP 2  입질 기다리기";
                case Phase.HitCut: return "STEP 3  걸었다!";
                case Phase.Fight: return "STEP 4  파이트";
                case Phase.Net: return "STEP 5  뜰채";
                case Phase.Reveal: return "STEP 5  정체 공개";
                case Phase.Lost: return "STEP 4  놓쳤다";
                default: return "STEP 6  오늘의 조과";
            }
        }

        private void DrawTrip()
        {
            var p = _s.Phase;
            if (p == Phase.HitCut) { DrawHitCut(); return; }
            if (p == Phase.DayEnd) { DrawDayEnd(); return; }

            // 위쪽 바
            Ui.Box(new Rect(10, 8, W - 20, 64), Ui.Panel, 16);
            Ui.Text(new Rect(22, 12, 200, 20), StepLabel(p), 12, Ui.Gold, TextAnchor.MiddleLeft, true);
            Ui.Text(new Rect(22, 30, 200, 22), _s.Spot.Name, 16, Color.white, TextAnchor.MiddleLeft, true);
            string wind = "바람 " + (_s.WindX < 0 ? "← " : "→ ") + System.Math.Abs(_s.WindX * 6).ToString("0.0") + "m/s";
            Ui.Chip(new Rect(22, 52, 92, 16), wind, Ui.PanelLight, Color.white, 9);
            Ui.Chip(new Rect(118, 52, 120, 16), _s.Spot.Time == TimeOfDay.Night ? "밤낚시 · 야경 ×" + _s.Spot.NightGoldBonus.ToString("0.0") : "해질녘 · 입질 ↑", new Color(1, 0.6f, 0.3f, 0.3f), Ui.Gold, 9);
            Ui.Text(new Rect(W - 170, 12, 150, 20), "미끼 " + _s.Bait + "  ·  조과 " + _s.TodayCatches.Count, 12, Color.white, TextAnchor.MiddleRight, true);
            Ui.Text(new Rect(W - 170, 32, 150, 20), "+" + _s.TripGold.ToString("N0") + " G", 14, Ui.Gold, TextAnchor.MiddleRight, true);
            Btn_(Btn.EndDay, new Rect(W - 92, 50, 70, 18), "철수하기", Ui.PanelLight, Dim, 9);

            switch (p)
            {
                case Phase.Aim: DrawAim(); DrawSonar(true); break;
                case Phase.CastRing: DrawRing(); break;
                case Phase.Flight: break;
                case Phase.Waiting:
                case Phase.Biting:
                case Phase.StrikeMiss:
                    DrawSonar(false); DrawBiteTimeline(); DrawWaitButtons(); break;
                case Phase.Fight: DrawFight(); break;
                case Phase.Net: DrawNet(); break;
                case Phase.Lost: DrawLost(); break;
                case Phase.Reveal: DrawReveal(); break;
            }
        }

        private void Hint(string s, float y = -1)
        {
            if (y < 0) y = H - 54;
            Ui.Box(new Rect(24, y, W - 48, 36), Ui.Panel, 18);
            Ui.Text(new Rect(24, y, W - 48, 36), s, 13, Color.white, TextAnchor.MiddleCenter, true, false);
        }

        private void DrawAim()
        {
            // 비거리 게이지
            var r = new Rect(18, H * 0.38f, 14, 180);
            Ui.Box(r, Ui.Panel, 7);
            float pw = (float)_s.AimPower;
            Ui.Box(new Rect(r.x + 2, r.yMax - 2 - (r.height - 4) * pw, r.width - 4, (r.height - 4) * pw), Ui.Gold, 5);
            CastJudge.Preview(_s.AimAngle, _s.AimPower, _s.WindX, C, out double px, out double pz);
            Ui.Text(new Rect(36, r.yMax - 18 - (r.height - 4) * pw, 80, 18), ((float)pz).ToString("0") + "m", 12, Ui.Gold, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < _s.Water.HotspotCount; i++)
            {
                var hs = _s.Water.Hotspots[i];
                if (Ui.WorldToPt(_cam, new Vector3((float)hs.X, 1.2f, (float)hs.Z), out var hp))
                    Ui.Chip(new Rect(hp.x - 34, hp.y - 26, 68, 18), "갈매기 포인트", new Color(1, 0.5f, 0.3f, 0.55f), Color.white, 9);
            }
            Hint(_down ? "좌우 = 방향 · 위로 밀기 = 멀리 · 놓으면 던지기" : "화면을 누르고 끌어서 조준하세요");
        }

        private void DrawRing()
        {
            var c = new Vector2(W * 0.5f, H * 0.56f);
            float t = (float)CastJudge.RingSize(_s.PhaseTime, C);
            float gold = (float)CastJudge.GoldRingSize(C);
            float R = 110;
            Ui.Ring(c, R * gold, 10, Ui.A(Ui.Gold, 0.55f));
            Ui.Ring(c, R * gold, 2, Ui.Gold);
            Ui.Ring(c, Mathf.Max(4, R * t), 4, Color.white);
            Ui.Text(new Rect(c.x - 100, c.y - 14, 200, 28), "TAP!", 22, Color.white, TextAnchor.MiddleCenter, true);
            Hint("흰 링이 금색 링과 겹칠 때 탭!");
        }

        private void DrawSonar(bool aiming)
        {
            var r = SonarRect;
            // 손목 어군탐지기
            Ui.Box(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), new Color(0.15f, 0.16f, 0.18f, 0.95f), 18);
            Ui.Box(r, new Color(0.02f, 0.09f, 0.12f, 0.95f), 14);
            Ui.Text(new Rect(r.x + 10, r.y + 2, r.width - 20, 16), "어탐 Lv." + _profile.Level(Gear.Finder), 10, Ui.Teal, TextAnchor.MiddleLeft, true, false);
            float max = (float)_s.RigDepthMax;
            float top = r.y + 18, bot = r.yMax - 22;
            double sx = aiming ? 0 : _s.FloatX, sz = aiming ? 0 : _s.FloatZ;
            if (aiming) CastJudge.Preview(_s.AimAngle, _s.AimPower, _s.WindX, C, out sx, out sz);
            // 바닥
            float bottom = (float)_s.Water.BottomAt(sx, sz);
            float by = Mathf.Lerp(top, bot, bottom / max);
            Ui.Box(new Rect(r.x + 4, by, r.width - 8, bot - by + 4), new Color(0.45f, 0.32f, 0.18f, 0.7f), 4);
            // 채비 수심
            float ry = Mathf.Lerp(top, bot, (float)_s.RigDepth / max);
            Ui.Box(new Rect(r.x + 6, ry - 1, r.width - 12, 2), Ui.Gold, 1);
            Ui.Text(new Rect(r.x + 8, ry - 16, 80, 14), "채비 " + _s.RigDepth.ToString("0.0") + "m", 9, Ui.Gold, TextAnchor.MiddleLeft, true);
            // 반응
            if (_learned == null) _learned = _profile.IsRegistered;
            int n = SonarReader.Scan(_s.Water, sx, sz, _s.RigDepth, _profile.Level(Gear.Finder), _learned, C, _blips);
            for (int i = 0; i < n; i++)
            {
                var b = _blips[i];
                float x = r.x + 14 + (float)(b.Distance / C.SonarRadius) * (r.width - 40) + Mathf.Sin(_time * 0.7f + i) * 3;
                float y = Mathf.Lerp(top, bot, (float)(b.Depth / max));
                float s = b.Class == SonarClass.SmallSchool ? 10 : b.Class == SonarClass.Medium ? 14 : 20;
                var col = b.Class == SonarClass.Rare ? new Color(1f, 0.45f, 0.8f) : b.DepthMatch ? Ui.Gold : Ui.Teal;
                int copies = b.Class == SonarClass.SmallSchool ? Mathf.Min(4, b.Count) : 1;
                for (int k = 0; k < copies; k++)
                    Ui.Tex(new Rect(x + k * 5 - s * 0.5f, y - s * 0.3f + (k % 2) * 4, s, s * 0.6f), MapArt.Arc, col);
                if (b.NameKnown) Ui.Text(new Rect(x - 20, y + 4, 60, 12), Catalog.AllSpecies[b.SpeciesIndex].Name, 8, col, TextAnchor.MiddleCenter);
            }
            Ui.Text(new Rect(r.x, bot + 2, r.width, 18), n == 0 ? "반응 없음" : "반응 " + n + " · 금색 = 수심 맞음", 9, Dim, TextAnchor.MiddleCenter);
            Ui.HitArea((int)Btn.SonarDrag, r);
            Btn_(Btn.DepthUp, new Rect(r.x - 34, r.y + 8, 28, 28), "▲", Ui.Panel, Color.white, 12);
            Btn_(Btn.DepthDown, new Rect(r.x - 34, r.y + 40, 28, 28), "▼", Ui.Panel, Color.white, 12);
        }

        private void DrawBiteTimeline()
        {
            // 찌 움직임 그래프 (최근 3초)
            var r = new Rect(14, H - 150, W - 28, 64);
            Ui.Box(r, Ui.Panel, 14);
            Ui.Text(new Rect(r.x + 12, r.y + 4, 150, 14), "찌 움직임", 10, Dim, TextAnchor.MiddleLeft, true, false);
            int len = _sinkHistory.Length;
            float bw = (r.width - 24) / len;
            for (int i = 0; i < len; i++)
            {
                float v = _sinkHistory[(_sinkHead + i) % len];
                if (v < 0.02f) continue;
                float h = v * 36;
                Ui.Box(new Rect(r.x + 12 + i * bw, r.yMax - 8 - h, Mathf.Max(1, bw - 0.5f), h), v > 0.6f ? Ui.Red : v > 0.25f ? Ui.Gold : Ui.Teal, 1);
            }
            var p = _s.Phase;
            string msg = p == Phase.StrikeMiss ? "탭해서 다시 던지기" :
                p == Phase.Biting && _s.FloatSink > 0.6f ? "지금! 탭해서 챔질!" :
                p == Phase.Biting ? "톡… 톡… 예신 · 아직 참으세요" :
                _s.Water != null && _s.ChumLeft > 0 ? "밑밥 효과 중 · 입질 ×1.5" : "찌가 쑥 잠기면 탭해서 챔질";
            Ui.Text(new Rect(r.x + 120, r.y + 4, r.width - 132, 14), msg, 11, p == Phase.Biting && _s.FloatSink > 0.6f ? Ui.Red : Color.white, TextAnchor.MiddleRight, true, false);
        }

        private void DrawWaitButtons()
        {
            if (_s.Phase == Phase.StrikeMiss) return;
            float y = H - 76;
            Btn_(Btn.Chum, new Rect(14, y, (W - 38) * 0.5f, 56 - 18), "밑밥 던지기 (" + _s.Chum + ")", _s.Chum > 0 ? new Color(0.85f, 0.5f, 0.25f, 0.95f) : Ui.PanelLight, Color.white, 13);
            Btn_(Btn.ReelIn, new Rect(24 + (W - 38) * 0.5f, y, (W - 38) * 0.5f, 56 - 18), "회수 · 다시 던지기", Ui.Panel, Color.white, 13);
        }

        private void DrawHitCut()
        {
            float bar = 70;
            Ui.Box(new Rect(-20, -60, W + 40, bar + 60), Color.black, 0);
            Ui.Box(new Rect(-20, H - bar, W + 40, bar + 80), Color.black, 0);
            var sp = _s.Hooked.Species;
            Ui.Text(new Rect(0, 16, W, 30), "히트!", 26, Ui.Gold, TextAnchor.MiddleCenter, true);
            Ui.Text(new Rect(0, H - 60, W, 22), SonarReader.ClassLabel(sp.SonarClass) + " 반응 · 정체는 끌어올려 봐야 알아요", 13, Color.white, TextAnchor.MiddleCenter);
            Ui.Text(new Rect(0, H - 36, W, 18), "탭해서 건너뛰기", 10, Dim, TextAnchor.MiddleCenter);
        }

        private void DrawFight()
        {
            var f = _s.FightSim;
            // 텐션 게이지 (오른쪽 세로)
            var g = new Rect(W - 40, H * 0.26f, 22, H * 0.42f);
            Ui.Box(new Rect(g.x - 3, g.y - 3, g.width + 6, g.height + 6), Ui.Panel, 13);
            float safeLo = 0.25f, safeHi = 0.82f;
            Ui.Box(new Rect(g.x, g.yMax - g.height * safeHi, g.width, g.height * (safeHi - safeLo)), new Color(0.3f, 0.9f, 0.5f, 0.25f), 6);
            Ui.Box(new Rect(g.x, g.y, g.width, g.height * (1 - safeHi)), new Color(1f, 0.3f, 0.3f, 0.3f), 6);
            float tz = Mathf.Clamp01((float)f.Tension);
            var tc = tz > safeHi ? Ui.Red : tz < safeLo ? new Color(0.6f, 0.8f, 1f) : Ui.Gold;
            Ui.Box(new Rect(g.x + 3, g.yMax - 3 - (g.height - 6) * tz, g.width - 6, (g.height - 6) * tz), tc, 5);
            Ui.Text(new Rect(g.x - 40, g.y - 22, 100, 16), "텐션", 10, Dim, TextAnchor.MiddleCenter, true);
            if (f.BreakMeter > 0.05) Ui.Text(new Rect(g.x - 110, g.y + 4, 104, 16), "줄 끊어져요!", 12, Ui.Red, TextAnchor.MiddleRight, true);
            if (f.SlackMeter > 0.3) Ui.Text(new Rect(g.x - 120, g.yMax - 20, 114, 16), "줄이 느슨해요", 12, new Color(0.6f, 0.8f, 1f), TextAnchor.MiddleRight, true);

            // 거리·체력
            var info = new Rect(14, 80, 170, 58);
            Ui.Box(info, Ui.Panel, 14);
            Ui.Text(new Rect(info.x + 12, info.y + 4, 150, 20), "거리 " + f.Distance.ToString("0.0") + "m", 15, Color.white, TextAnchor.MiddleLeft, true);
            Ui.Text(new Rect(info.x + 12, info.y + 22, 150, 14), "물고기 체력", 9, Dim);
            Ui.Bar(new Rect(info.x + 12, info.y + 38, 146, 8), (float)f.Stamina, Ui.Teal, Ui.PanelLight);

            // 정체 추리
            if (_s.GuessChoice < 0 && _s.GuessCount > 0)
            {
                Ui.Text(new Rect(14, 144, 200, 16), "정체를 맞히면 +" + C.GuessBonusGold + "G", 10, Ui.Gold, TextAnchor.MiddleLeft, true);
                for (int i = 0; i < _s.GuessCount; i++)
                    Btn_(Btn.Guess0 + i, new Rect(14 + (i % 2) * 88, 162 + (i / 2) * 34, 82, 28), Catalog.AllSpecies[_s.GuessOptions[i]].Name + "?", Ui.Panel, Color.white, 12);
            }
            else if (_s.GuessChoice >= 0)
                Ui.Chip(new Rect(14, 146, 150, 22), "추리: " + Catalog.AllSpecies[_s.GuessChoice].Name, Ui.Panel, Ui.Gold, 11);

            // 이벤트
            switch (f.EventPhase)
            {
                case FightEventPhase.Jump:
                    Big("손 떼!!", "바늘털이! " + f.EventTimeLeft.ToString("0.0") + "초 안에", Ui.Red); break;
                case FightEventPhase.SharkWarn:
                    Big("상어 접근!", "곧 연타 준비!", Ui.Red); break;
                case FightEventPhase.SharkMash:
                    Big("연타!! " + f.SharkTaps + "/" + C.SharkMashTaps, f.EventTimeLeft.ToString("0.0") + "초", Ui.Gold); break;
                default:
                    if (f.Dashing)
                        Big(f.FishDir < 0 ? "← 왼쪽으로 째요!" : "오른쪽으로 째요! →", f.FishDir < 0 ? "누른 채 오른쪽으로 밀어 버티기" : "누른 채 왼쪽으로 밀어 버티기", Ui.Gold, 0.3f);
                    break;
            }
            // 기울기 표시
            var tb = new Rect(W * 0.5f - 80, H - 92, 160, 8);
            Ui.Box(tb, Ui.Panel, 4);
            Ui.Circle(new Vector2(tb.center.x + _tilt * 76, tb.center.y), 7, _reel ? Ui.Gold : Color.white);
            Hint(_reel ? "감는 중 · 텐션이 빨간색이면 손을 떼요" : "꾹 눌러 감기 · 누른 채 좌우로 밀어 낚싯대 기울이기");
        }

        private void Big(string title, string sub, Color c, float y = 0.4f)
        {
            float yy = H * y;
            float pulse = 1 + Mathf.Sin(_time * 14) * 0.04f;
            Ui.Text(new Rect(0, yy, W, 40), title, 30 * pulse, c, TextAnchor.MiddleCenter, true);
            Ui.Text(new Rect(0, yy + 40, W, 20), sub, 13, Color.white, TextAnchor.MiddleCenter, true);
        }

        private void DrawNet()
        {
            if (!Ui.WorldToPt(_cam, SurfaceFishPos(), out var fp)) fp = new Vector2(W * 0.5f, H * 0.6f);
            var center = new Vector2(W * 0.5f, fp.y);
            float R = 70;
            float off = (float)_s.NetLanding.FishOffset;
            Ui.Ring(center, R, 4, Ui.A(Color.white, 0.9f));
            Ui.Ring(center, R * (1 + (float)C.NetPerfect), 2, Ui.A(Ui.Gold, 0.6f));
            var fc = new Vector2(center.x + off * R, center.y);
            float err = Mathf.Abs(off);
            Ui.Ring(fc, R * 0.86f, 3, err <= C.NetPerfect ? Ui.Gold : err <= C.NetGood ? Ui.Teal : Ui.A(Ui.Red, 0.8f));
            Big("뜰채!", "두 원이 겹칠 때 탭 · 남은 기회 " + (C.NetAttempts - _s.NetLanding.Misses), Ui.Teal, 0.22f);
        }

        private void DrawLost()
        {
            string why;
            switch (_s.LostReason)
            {
                case FightOutcome.LineBreak: why = "줄이 끊어졌어요"; break;
                case FightOutcome.HookOut: why = "바늘이 빠졌어요"; break;
                case FightOutcome.SpoolOut: why = "줄이 다 풀려 버렸어요"; break;
                default: why = "물고기가 도망쳤어요"; break;
            }
            var r = new Rect(24, H * 0.34f, W - 48, 150);
            Ui.Box(r, Ui.Panel, 20);
            Ui.Text(new Rect(r.x, r.y + 18, r.width, 30), "놓쳤다…", 24, Ui.Red, TextAnchor.MiddleCenter, true);
            Ui.Text(new Rect(r.x, r.y + 54, r.width, 22), why, 15, Color.white, TextAnchor.MiddleCenter, true);
            string tip = _s.LostReason == FightOutcome.LineBreak ? "텐션이 빨간색일 때는 손을 떼세요 · 장비에서 낚싯대 강화" :
                _s.LostReason == FightOutcome.HookOut ? "줄이 느슨하면 바늘이 빠져요 · 조금씩 감아 주세요" : "다음엔 잡을 수 있어요!";
            Ui.Text(new Rect(r.x + 16, r.y + 82, r.width - 32, 36), tip, 11, Dim, TextAnchor.MiddleCenter, false, false, true);
            Ui.Text(new Rect(r.x, r.yMax - 26, r.width, 18), "탭해서 계속", 11, Dim, TextAnchor.MiddleCenter);
        }

        private void DrawReveal()
        {
            var rec = _s.LastCatch;
            var sp = rec.Species;
            var dex = _s.LastDex;
            float a = Mathf.Clamp01(_revealT / 0.5f);
            // 위: 이름표
            var top = new Rect(20, 84, W - 40, 92);
            Ui.Box(top, Ui.A(Ui.Panel, a), 18);
            Ui.Text(new Rect(top.x + 16, top.y + 8, 200, 16), "No." + Catalog.DexNo(sp).ToString("00") + "  " + RarityLabel(sp.Rarity), 11, Ui.A(Ui.Gold, a), TextAnchor.MiddleLeft, true);
            Ui.Text(new Rect(top.x + 16, top.y + 24, top.width - 32, 34), sp.Name + (string.IsNullOrEmpty(sp.Hanja) ? "" : "  " + sp.Hanja), 26, Ui.A(Color.white, a), TextAnchor.MiddleLeft, true);
            Ui.Text(new Rect(top.x + 16, top.y + 58, top.width - 32, 16), sp.Latin, 11, Ui.A(Dim, a), TextAnchor.MiddleLeft, false, false);
            string stars = rec.Stars >= 3 ? "★★★" : rec.Stars == 2 ? "★★☆" : "★☆☆";
            Ui.Text(new Rect(top.x + 16, top.y + 4, top.width - 32, 22), stars, 16, Ui.A(Ui.Gold, a), TextAnchor.MiddleRight, true);

            // 아래: 기록
            var b = new Rect(20, H - 196, W - 40, 150);
            Ui.Box(b, Ui.A(Ui.Panel, a), 18);
            Ui.Text(new Rect(b.x + 16, b.y + 10, b.width - 32, 28), rec.LengthCm.ToString("0.0") + "cm  ·  " + rec.WeightKg.ToString("0.00") + "kg", 20, Ui.A(Color.white, a), TextAnchor.MiddleLeft, true);
            Ui.Text(new Rect(b.x + 16, b.y + 38, b.width - 32, 18), "상위 " + rec.TopPercentDisplay + "%" + (rec.IsTrophy ? "  트로피급!" : "") + (rec.Half ? "  (반쪽)" : ""), 13, Ui.A(rec.IsTrophy ? Ui.Gold : Dim, a), TextAnchor.MiddleLeft, true);
            string net = rec.Net == NetGrade.Perfect ? "뜰채 PERFECT +30%" : rec.Net == NetGrade.Good ? "뜰채 GOOD" : "뜰채 NORMAL";
            Ui.Text(new Rect(b.x + 16, b.y + 58, b.width - 32, 18), net + (rec.Combo > 1 ? "  ·  콤보 ×" + rec.Combo : ""), 12, Ui.A(Color.white, a), TextAnchor.MiddleLeft);
            string guess = _s.GuessChoice < 0 ? "" : rec.GuessedRight ? "정체 추리 성공! +" + C.GuessBonusGold + "G" : "추리 실패 (" + Catalog.AllSpecies[_s.GuessChoice].Name + "?)";
            Ui.Text(new Rect(b.x + 16, b.y + 78, b.width - 32, 18), guess, 12, Ui.A(rec.GuessedRight ? Ui.Teal : Dim, a), TextAnchor.MiddleLeft, true);
            Ui.Text(new Rect(b.x + 16, b.y + 100, b.width - 32, 24), "+" + (rec.Gold + rec.BonusGold).ToString("N0") + " G", 20, Ui.A(Ui.Gold, a), TextAnchor.MiddleLeft, true);
            Ui.Text(new Rect(b.x + 16, b.y + 102, b.width - 32, 20), "도감 " + dex.RegisteredAfter + "/" + Catalog.DexTotal, 12, Ui.A(Dim, a), TextAnchor.MiddleRight, true);
            Ui.Text(new Rect(0, H - 40, W, 18), "탭해서 계속", 11, Ui.A(Dim, a), TextAnchor.MiddleCenter);

            // 도장
            if (dex.IsNew || dex.NewRecord)
            {
                float st = _stampAt > 0 ? 0 : Mathf.Clamp01((_revealT - 0.9f) / 0.18f);
                if (st > 0)
                {
                    float s = Mathf.Lerp(2.2f, 1f, st);
                    var c = new Vector2(W - 78, 220);
                    var col = Ui.A(new Color(0.9f, 0.2f, 0.2f), st * 0.92f);
                    Ui.Ring(c, 40 * s, 4, col);
                    Ui.Text(new Rect(c.x - 50 * s, c.y - 16 * s, 100 * s, 32 * s), dex.IsNew ? "신규 등록" : "기록 갱신", 15 * s, col, TextAnchor.MiddleCenter, true, false);
                }
            }
        }

        private static string RarityLabel(Rarity r)
        {
            switch (r)
            {
                case Rarity.Uncommon: return "보통";
                case Rarity.Rare: return "희귀";
                case Rarity.Legend: return "전설";
                default: return "흔함";
            }
        }

        private void DrawDayEnd()
        {
            Ui.Box(new Rect(-40, -80, W + 80, H + 160), new Color(0.02f, 0.02f, 0.05f, 0.55f), 0);
            Ui.Text(new Rect(0, 16, W, 22), StepLabel(Phase.DayEnd), 12, Ui.Gold, TextAnchor.MiddleCenter, true);
            Ui.Text(new Rect(0, 38, W, 32), _s.Spot.Name + " 조과", 24, Color.white, TextAnchor.MiddleCenter, true);
            var list = new Rect(18, 82, W - 36, H - 270);
            Ui.Box(list, Ui.Panel, 18);
            int n = _s.TodayCatches.Count;
            if (n == 0) Ui.Text(list, "오늘은 꽝… 내일은 대물!", 15, Dim, TextAnchor.MiddleCenter, true);
            float rowH = Mathf.Min(40, (list.height - 16) / Mathf.Max(1, n));
            int maxRows = Mathf.FloorToInt((list.height - 16) / rowH);
            for (int i = 0; i < n && i < maxRows; i++)
            {
                var c = _s.TodayCatches[i];
                float y = list.y + 8 + i * rowH;
                if (_icons.Color != null) Ui.Tex(new Rect(list.x + 8, y, rowH * 1.3f, rowH), _icons.Color, Color.white, ScaleMode.ScaleToFit, _icons.Uv(c.SpeciesIndex));
                Ui.Text(new Rect(list.x + 16 + rowH * 1.3f, y, 140, rowH), c.Species.Name + "  " + c.LengthCm.ToString("0") + "cm" + (c.IsTrophy ? "" : ""), 13, Color.white, TextAnchor.MiddleLeft, true, false);
                Ui.Text(new Rect(list.x, y, list.width - 14, rowH), (c.Gold + c.BonusGold).ToString("N0") + "G", 13, Ui.Gold, TextAnchor.MiddleRight, true, false);
            }

            float by = H - 178;
            if (_s.BottleFound)
            {
                if (!_bottleOpened) Btn_(Btn.OpenBottle, new Rect(18, by, W - 36, 34), "물에 뜬 유리병을 건졌어요! 열어 보기", new Color(0.3f, 0.55f, 0.8f, 0.95f), Color.white, 13);
                else Ui.Text(new Rect(18, by, W - 36, 34), "「어린 시절 이 강에서 아버지와 잉어를 잡았지요. 당신도 좋은 기억 남기길.」", 11, Ui.Paper, TextAnchor.MiddleCenter, false, true, true);
            }
            Ui.Text(new Rect(18, by + 40, W - 36, 30), "합계 +" + _s.TripGold.ToString("N0") + " G", 22, Ui.Gold, TextAnchor.MiddleCenter, true);
            if (_settledGold >= 0) Ui.Text(new Rect(18, by + 66, W - 36, 18), "정산 완료 · 보유 " + _profile.Gold.ToString("N0") + "G", 11, Dim, TextAnchor.MiddleCenter);
            float bw = (W - 46) / 3f;
            Btn_(_settledGold < 0 ? Btn.Settle : Btn.ToUpgrade, new Rect(14, H - 70, bw, 50), _settledGold < 0 ? "정산하기" : "장비 강화", Ui.Gold, Ink, 14);
            Btn_(Btn.AgainSameSpot, new Rect(23 + bw, H - 70, bw, 50), "한 판 더", Ui.Teal, Ink, 14);
            Btn_(Btn.ToMap, new Rect(32 + bw * 2, H - 70, bw, 50), "지도로", Ui.Panel, Color.white, 14);
        }

        // ───────────── 도감 ─────────────

        private void DrawDex()
        {
            Ui.Box(new Rect(-40, -80, W + 80, H + 160), new Color(0.94f, 0.9f, 0.8f, 0.97f), 0);
            Ui.Text(new Rect(18, 10, 200, 32), "어탁 도감", 24, Ink, TextAnchor.MiddleLeft, true, false);
            Ui.Text(new Rect(18, 40, 260, 18), "등록 " + _profile.RegisteredCount + " / " + Catalog.DexTotal + " · 총 " + _profile.TotalCatches + "마리", 12, Ui.A(Ink, 0.7f), TextAnchor.MiddleLeft, false, false);
            Btn_(Btn.Back, new Rect(W - 86, 14, 72, 32), _dexSel >= 0 ? "목록" : "닫기", Ui.A(Ink, 0.85f), Ui.Paper, 13);

            if (_dexSel >= 0) { DrawDexDetail(_dexSel); return; }
            int cols = 4;
            float cw = (W - 28) / cols, chh = cw * 0.95f;
            for (int i = 0; i < Catalog.AllSpecies.Length; i++)
            {
                var sp = Catalog.AllSpecies[i];
                bool reg = _profile.IsRegistered(i);
                var r = new Rect(14 + (i % cols) * cw, 68 + (i / cols) * (chh + 6), cw - 6, chh);
                Ui.Button((int)Btn.Dex0 + i, r, "", reg ? new Color(1, 1, 1, 0.55f) : new Color(0, 0, 0, 0.06f), Ink, 10, 10);
                if (_icons.Ink != null) Ui.Tex(new Rect(r.x + 4, r.y + 4, r.width - 8, r.height - 24), _icons.Ink, reg ? Color.white : new Color(1, 1, 1, 0.18f), ScaleMode.ScaleToFit, _icons.Uv(i));
                Ui.Text(new Rect(r.x, r.yMax - 20, r.width, 16), reg ? sp.Name : "No." + (i + 1).ToString("00"), 11, Ui.A(Ink, reg ? 1 : 0.45f), TextAnchor.MiddleCenter, reg, false);
                if (reg && _profile.Dex[i].BestStars >= 3) Ui.Text(new Rect(r.x + 4, r.y + 2, 30, 14), "★", 11, new Color(0.85f, 0.2f, 0.15f), TextAnchor.MiddleLeft, true, false);
            }
        }

        private void DrawDexDetail(int i)
        {
            var sp = Catalog.AllSpecies[i];
            bool reg = _profile.IsRegistered(i);
            var e = _profile.Dex[i];
            var art = new Rect(20, 70, W - 40, (W - 40) * 0.62f);
            Ui.Box(art, new Color(1, 1, 1, 0.5f), 16);
            if (_icons.Ink != null) Ui.Tex(art, reg ? (Texture)_icons.Ink : _icons.Ink, reg ? Color.white : new Color(1, 1, 1, 0.15f), ScaleMode.ScaleToFit, _icons.Uv(i));
            if (reg) { Ui.Ring(new Vector2(art.xMax - 36, art.y + 34), 22, 3, new Color(0.85f, 0.2f, 0.15f, 0.9f)); Ui.Text(new Rect(art.xMax - 66, art.y + 22, 60, 24), sp.Name.Substring(0, 1), 18, new Color(0.85f, 0.2f, 0.15f), TextAnchor.MiddleCenter, true, false); }
            float y = art.yMax + 12;
            Ui.Text(new Rect(20, y, W - 40, 30), reg ? sp.Name + "  " + sp.Hanja : "???", 24, Ink, TextAnchor.MiddleLeft, true, false);
            Ui.Text(new Rect(20, y + 30, W - 40, 18), "No." + (i + 1).ToString("00") + " · " + RarityLabel(sp.Rarity) + " · " + (sp.Water == Water.Salt ? "바다" : "민물") + (reg ? " · " + sp.Latin : ""), 12, Ui.A(Ink, 0.7f), TextAnchor.MiddleLeft, false, false);
            Ui.Text(new Rect(20, y + 56, W - 40, 70), reg ? sp.Desc : "힌트: " + sp.Hint, 13, Ink, TextAnchor.UpperLeft, false, false, true);
            if (reg)
            {
                var rr = new Rect(20, y + 132, W - 40, 76);
                Ui.Box(rr, new Color(0, 0, 0, 0.07f), 12);
                Ui.Text(new Rect(rr.x + 14, rr.y + 8, rr.width - 28, 20), "최대 " + e.MaxLengthCm.ToString("0.0") + "cm · " + e.MaxWeightKg.ToString("0.00") + "kg", 15, Ink, TextAnchor.MiddleLeft, true, false);
                Ui.Text(new Rect(rr.x + 14, rr.y + 30, rr.width - 28, 18), "잡은 수 " + e.Count + "마리 · 최고 상위 " + System.Math.Max(1, (int)System.Math.Ceiling(e.BestTopPercent * 100)) + "%", 12, Ui.A(Ink, 0.75f), TextAnchor.MiddleLeft, false, false);
                Ui.Text(new Rect(rr.x + 14, rr.y + 50, rr.width - 28, 18), "크기 " + sp.LenMin.ToString("0") + "~" + sp.LenMax.ToString("0") + "cm", 12, Ui.A(Ink, 0.75f), TextAnchor.MiddleLeft, false, false);
            }
        }

        // ───────────── 장비 ─────────────

        private void DrawUpgrade()
        {
            Ui.Box(new Rect(-40, -80, W + 80, H + 160), new Color(0.03f, 0.04f, 0.08f, 0.82f), 0);
            Ui.Text(new Rect(18, 10, 200, 32), "장비 강화", 24, Color.white, TextAnchor.MiddleLeft, true);
            Ui.Chip(new Rect(18, 44, 130, 24), _profile.Gold.ToString("N0") + " G", Ui.Panel, Ui.Gold, 13);
            Btn_(Btn.Back, new Rect(W - 86, 14, 72, 32), "닫기", Ui.PanelLight, Color.white, 13);
            float y = 84, h = Mathf.Min(120, (H - 110) / 4f);
            for (int gi = 0; gi < 4; gi++)
            {
                var g = (Gear)gi;
                int lv = _profile.Level(g);
                var r = new Rect(14, y + gi * (h + 8), W - 28, h);
                Ui.Box(r, Ui.Panel, 16);
                Ui.Text(new Rect(r.x + 16, r.y + 10, 200, 24), Profile.GearName(g) + "  Lv." + lv, 17, Color.white, TextAnchor.MiddleLeft, true);
                for (int k = 0; k < Profile.MaxGearLevel; k++)
                    Ui.Circle(new Vector2(r.x + 22 + k * 14, r.y + 42), 4, k < lv ? Ui.Gold : Ui.PanelLight);
                Ui.Text(new Rect(r.x + 16, r.y + 52, r.width - 150, 40), Profile.GearEffect(g, lv) + (lv < Profile.MaxGearLevel ? "\n다음: " + Profile.GearEffect(g, lv + 1) : ""), 11, Dim, TextAnchor.UpperLeft, false, false, true);
                if (lv < Profile.MaxGearLevel)
                {
                    int cost = Profile.UpgradeCost(g, lv);
                    bool can = _profile.Gold >= cost;
                    Btn_(Btn.UpFinder + gi, new Rect(r.xMax - 124, r.y + (h - 44) * 0.5f, 110, 44), cost.ToString("N0") + " G", can ? Ui.Gold : Ui.PanelLight, can ? Ink : Dim, 14, 14);
                }
                else Ui.Text(new Rect(r.xMax - 124, r.y, 110, h), "MAX", 16, Ui.Gold, TextAnchor.MiddleCenter, true);
            }
        }

        // ───────────── 배너 ─────────────

        private void DrawBanner()
        {
            if (_banner == null || _time > _bannerUntil) return;
            float left = _bannerUntil - _time;
            float a = Mathf.Clamp01(left / 0.25f);
            float y = H * 0.30f;
            Ui.Text(new Rect(0, y, W, 40), _banner, 28, Ui.A(_bannerColor, a), TextAnchor.MiddleCenter, true);
            if (!string.IsNullOrEmpty(_bannerSub)) Ui.Text(new Rect(20, y + 38, W - 40, 20), _bannerSub, 13, Ui.A(Color.white, a), TextAnchor.MiddleCenter, true);
        }
    }
}
