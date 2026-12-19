using DeepCast.Art;
using DeepCast.Audio;
using DeepCast.Core;
using DeepCast.Feedback;
using DeepCast.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DeepCast
{
    public enum Screen2 { Map, Trip, Dex, Upgrade }

    /// <summary>
    /// 씬에 이 컴포넌트 하나만 두면 카메라·풍경·낚싯대·물속 컷·사운드·HUD를 전부 코드로 만듭니다.
    /// 흐름: 입력 → Core FishingSession(1/120s 고정 스텝) → 이벤트(소리·햅틱·연출) → 렌더.
    /// 규칙은 전부 Core에 있고, 이 클래스는 보여 주기와 입력 전달만 합니다.
    /// </summary>
    public sealed partial class DeepCastGame : MonoBehaviour
    {
        const string PrefProfile = "dc.profile";
        static readonly Vector3 CamPos = new Vector3(0.05f, 1.75f, -0.6f);

        // Core
        private Profile _profile;
        private FishingSession _s;
        private Config C => Config.Standard;

        // 보기
        private Camera _cam;
        private Scenery _scenery;
        private TackleView _tackle;
        private Underwater _under;
        private Particles _fx, _glow, _ripples;
        private FishModel _revealFish, _surfaceFish;
        private Sound _sound;
        private Icons _icons;
        private SkyPalette _pal;
        private Material _lineMat;

        private Screen2 _screen = Screen2.Map;
        private int _mapSel;
        private int _dexSel = -1;
        private float _time;

        // 입력
        private bool _down, _wasDown;
        private Vector2 _downPt, _pt;
        private int _downButton = -1;
        private float _aimPower0;
        private bool _reel;
        private float _tilt;
        private float _tilt0;

        // 연출 상태
        private Vector3 _camLook = new Vector3(0, 0.5f, 20);
        private Vector3 _camLookVel;
        private float _shake;
        private float _jumpT = -1;
        private Vector3 _fishPt;
        private float _revealT;
        private float _stampAt = -1;
        private readonly float[] _sinkHistory = new float[90];
        private readonly float[] _nibbleMarks = new float[8];
        private int _nibbleMarkCount;
        private int _sinkHead;
        private float _sinkSampleIn;
        private string _banner, _bannerSub;
        private float _bannerUntil;
        private Color _bannerColor = Color.white;
        private float _gullIn = 3;
        private int _settledGold = -1;
        private bool _bottleOpened;

        private void Awake()
        {
            Application.targetFrameRate = Mathf.Max(60, Mathf.RoundToInt((float)UnityEngine.Screen.currentResolution.refreshRateRatio.value));
            UnityEngine.Screen.sleepTimeout = SleepTimeout.NeverSleep;
            QualitySettings.vSyncCount = 0;

            _profile = Profile.Deserialize(PlayerPrefs.GetString(PrefProfile, ""));
            var today = System.DateTime.Now;
            if (_profile.GrantDailyTicket(today.Year * 10000 + today.Month * 100 + today.Day)) Save();
            _s = new FishingSession(C, _profile, (ulong)System.DateTime.Now.Ticks);
            _mapSel = System.Math.Max(0, System.Array.FindIndex(Catalog.Spots, sp => sp.Id == _profile.LastSpot));

            BuildCamera();
            _pal = SkyPalette.For(TimeOfDay.Dusk);
            Atmosphere.Apply(_pal);
            Atmosphere.Tick(0);

            var world = Meshes.Group("World", transform);
            _lineMat = Mats.Fx(Mats.White, false, 3150);
            _lineMat.SetColor("_Color", new Color(1f, 0.97f, 0.9f, 0.85f));
            _fx = new Particles("Fx", world, _cam.transform, Mats.Fx(Mats.SoftDot, false, 3300));
            _glow = new Particles("Glow", world, _cam.transform, Mats.Fx(Mats.SoftDot, true, 3310), 384);
            _ripples = new Particles("Ripples", world, _cam.transform, Mats.Fx(Mats.Ring, false, 3010), 96);
            _scenery = new Scenery(world, _cam.transform, _glow) { Fx = _fx, RippleFx = _ripples };
            _tackle = new TackleView(world, _lineMat);
            _under = new Underwater(world, _cam.transform, _lineMat);
            _revealFish = new FishModel(world, "RevealFish");
            _surfaceFish = new FishModel(world, "SurfaceFish");
            _sound = new Sound(gameObject);
            _icons = new Icons(world);

            Ui.Font(UnityEngine.Font.CreateDynamicFontFromOSFont(new[] { "Apple SD Gothic Neo", "AppleSDGothicNeo-Bold", "Helvetica Neue", "Arial" }, 32));
            PreviewSpot(Catalog.Spots[_mapSel]);
        }

        private void Start()
        {
            _icons.EnsureRendered();
        }

        private void BuildCamera()
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(transform, false);
            _cam = camGo.AddComponent<Camera>();
            _cam.fieldOfView = 60f;
            _cam.nearClipPlane = 0.08f;
            _cam.farClipPlane = 1200f;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = Color.black;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = CamPos;
            var data = _cam.GetUniversalAdditionalCameraData();
            var uber = Shader.Find("Hidden/Universal Render Pipeline/UberPost");
            data.renderPostProcessing = uber != null && uber.isSupported;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            if (FindAnyObjectByType<Volume>() != null) return; // 에디터 메뉴로 만든 씬의 후처리 볼륨 사용
            var vol = new GameObject("PostFX").AddComponent<Volume>();
            vol.transform.SetParent(transform, false);
            vol.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.9f); bloom.threshold.Override(1.0f); bloom.scatter.Override(0.7f);
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
            profile.Add<Vignette>(true).intensity.Override(0.28f);
            vol.profile = profile;
        }

        /// <summary>지도에서 고른 낚시터 풍경을 미리 보여 줌 (출발 전 배경)</summary>
        private void PreviewSpot(Spot spot)
        {
            if (!spot.Ready) return;
            _pal = SkyPalette.For(spot.Time);
            Atmosphere.Apply(_pal);
            var preview = new WaterColumn();
            var rng = new Rng(7);
            preview.Setup(spot, spot.Time, Season.Winter, ref rng, C);
            _scenery.Build(spot, _pal, preview);
            _tackle.SetNight(spot.Time == TimeOfDay.Night);
            _sound.SetAmbience(spot.Time == TimeOfDay.Night);
        }

        private void StartTrip(Spot spot)
        {
            var now = System.DateTime.Now;
            if (!_s.StartTrip(spot, TripBuffs.None, now.Month)) return;
            _pal = SkyPalette.For(spot.Time);
            Atmosphere.Apply(_pal);
            _scenery.Build(spot, _pal, _s.Water);
            _tackle.SetNight(spot.Time == TimeOfDay.Night);
            _sound.SetAmbience(spot.Time == TimeOfDay.Night);
            _screen = Screen2.Trip;
            _settledGold = -1;
            _bottleOpened = false;
            Save();
            Banner(spot.Name, spot.Time == TimeOfDay.Night ? "밤낚시 · 전자찌 · 야경 보너스 ×1.2" : "해질녘 · 입질이 좋은 시간", 2.2f, Ui.Gold);
        }

        private void Save()
        {
            PlayerPrefs.SetString(PrefProfile, _profile.Serialize());
            PlayerPrefs.Save();
        }

        private void OnApplicationPause(bool paused)
        {
            _sound?.Pause(paused);
            if (paused) { Haptics.ContinuousStop(); Save(); }
            else Sound.ApplyAmbientSession();
        }

        // ───────────── 프레임 ─────────────

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            _time += dt;
            Ui.Measure();
            PollInput(dt);

            if (_screen == Screen2.Trip)
            {
                _s.Tick(dt, _reel, _tilt);
                HandleEvents();
                if (_s.Phase == Phase.Map) _screen = Screen2.Map;
            }

            UpdateVisuals(dt);
            _fx.Tick(dt); _glow.Tick(dt); _ripples.Tick(dt);
            Atmosphere.Tick(_time, _under.Active ? 0.09f : -1);
            Haptics.FightTension(_screen == Screen2.Trip && _s.Phase == Phase.Fight ? (float)_s.FightSim.Tension : 0,
                _screen == Screen2.Trip && _s.Phase == Phase.Fight && _reel);
            _sound.Reel(_screen == Screen2.Trip && _s.Phase == Phase.Fight && _reel ? 1 - Mathf.Clamp01((float)_s.FightSim.Tension - 0.3f) : 0, dt);
        }

        // ── 입력 ──

        private void PollInput(float dt)
        {
            var pointer = Pointer.current;
            _wasDown = _down;
            _down = pointer != null && pointer.press.isPressed;
            if (pointer != null) _pt = Ui.ScreenToPt(pointer.position.ReadValue());
            bool began = _down && !_wasDown, ended = !_down && _wasDown;

            // 에디터 키보드: Space = 탭/감기, A·D = 낚싯대 기울이기
            var kb = Keyboard.current;
            bool keyTap = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame);
            bool keyHold = kb != null && kb.spaceKey.isPressed;
            float keyTilt = kb == null ? 0 : (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? -1 : 0) + (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1 : 0);

            if (began)
            {
                _downPt = _pt;
                _downButton = Ui.HitTest(_pt);
                _aimPower0 = (float)_s.AimPower;
                _tilt0 = _tilt;
                if (_downButton < 0) OnPress();
            }
            if (_down && _downButton == (int)Btn.SonarDrag) DragSonar();
            if (_down && _downButton < 0) OnHold();
            if (ended)
            {
                int up = Ui.HitTest(_pt);
                if (_downButton >= 0 && up == _downButton) OnButton((Btn)_downButton);
                else if (_downButton < 0) OnRelease();
                _downButton = -1;
            }
            if (keyTap) { OnPress(); OnRelease(); }

            // 파이트: 꾹 누르기 = 감기, 누른 채 좌우로 밀기 = 낚싯대 기울이기
            bool fight = _screen == Screen2.Trip && _s.Phase == Phase.Fight;
            _reel = fight && ((_down && _downButton < 0) || keyHold) && _s.FightSim.EventPhase != FightEventPhase.SharkMash;
            if (fight && _down && _downButton < 0) _tilt = Mathf.Clamp(_tilt0 + (_pt.x - _downPt.x) / 90f, -1, 1);
            else if (fight && keyTilt != 0) _tilt = Mathf.MoveTowards(_tilt, keyTilt, dt * 4);
            else _tilt = Mathf.MoveTowards(_tilt, 0, dt * 1.2f);
        }

        private void OnPress()
        {
            if (_screen != Screen2.Trip) return;
            switch (_s.Phase)
            {
                case Phase.CastRing:
                case Phase.Biting:
                case Phase.HitCut:
                case Phase.Net:
                    _s.Tap();
                    break;
                case Phase.Fight:
                    if (_s.FightSim.EventPhase == FightEventPhase.SharkMash) _s.Tap();
                    break;
            }
        }

        private void OnHold()
        {
            if (_screen != Screen2.Trip || _s.Phase != Phase.Aim) return;
            // 조준: 좌우 = 방향, 위로 밀기 = 멀리
            float dx = _pt.x - _downPt.x, dy = _downPt.y - _pt.y;
            _s.SetAim(Mathf.Clamp(dx / 140f, -1, 1) * 0.26f, Mathf.Clamp01(_aimPower0 + dy / 260f));
        }

        private void OnRelease()
        {
            if (_screen != Screen2.Trip) return;
            switch (_s.Phase)
            {
                case Phase.Aim: _s.ReleaseAim(); break;
                case Phase.StrikeMiss:
                case Phase.Lost:
                case Phase.Reveal:
                    _s.Tap();
                    break;
            }
        }

        private void DragSonar()
        {
            var r = SonarRect;
            float t = Mathf.InverseLerp(r.y + 18, r.yMax - 22, _pt.y);
            _s.SetRigDepth(t * _s.RigDepthMax);
        }

        // ── Core 이벤트 → 소리·햅틱·연출 ──

        private void HandleEvents()
        {
            var ev = _s.Events;
            for (int i = 0; i < ev.Count; i++)
            {
                var e = ev[i];
                switch (e.Kind)
                {
                    case SessionEventKind.RingStart: Haptics.CastRelease(); _sound.Play(Sfx.Tap, 0.5f); break;
                    case SessionEventKind.Cast:
                        _sound.Play(Sfx.CastWhoosh);
                        var g = (CastGrade)e.Value;
                        if (g == CastGrade.Perfect) { _sound.Play(Sfx.CastPerfect); Haptics.CastPerfect(); Banner("PERFECT", "비거리 +20% · 정확도 최고", 1.2f, Ui.Gold); }
                        else if (g == CastGrade.Good) { _sound.Play(Sfx.CastGood); Haptics.CastGood(); Banner("GOOD", "비거리 +8%", 1.0f, Ui.Teal); }
                        else { Haptics.CastNormal(); Banner("NORMAL", "링이 금색에 겹칠 때 탭하면 더 멀리", 1.0f, Color.white); }
                        break;
                    case SessionEventKind.Splash:
                        var fp = FloatWorld();
                        _scenery.Splash(fp, 10, 0.7f);
                        _scenery.Ripple(fp, 0.3f, 3.2f, 1.6f, 0.7f);
                        _sound.Play(Sfx.Splash, 0.8f);
                        Haptics.Splash();
                        _nibbleMarkCount = 0;
                        System.Array.Clear(_sinkHistory, 0, _sinkHistory.Length);
                        if (_s.LastCast.HitHotspot) Banner("포인트 명중!", "갈매기 떼 아래 · 대물 확률 ×2", 1.6f, new Color(1f, 0.55f, 0.35f));
                        break;
                    case SessionEventKind.Nibble:
                        _scenery.Ripple(FloatWorld(), 0.25f, 1.2f, 0.9f, 0.6f);
                        _sound.Play(Sfx.Nibble, 0.9f, Random.Range(0.92f, 1.1f));
                        Haptics.Nibble();
                        if (_nibbleMarkCount < _nibbleMarks.Length) _nibbleMarks[_nibbleMarkCount++] = _time;
                        break;
                    case SessionEventKind.MainBite:
                        _scenery.Ripple(FloatWorld(), 0.3f, 2.4f, 1.2f, 0.85f);
                        _sound.Play(Sfx.Plop);
                        Haptics.MainBite();
                        break;
                    case SessionEventKind.StrikeEarly:
                        _sound.Play(Sfx.StrikeMiss); Haptics.StrikeMiss();
                        Banner("빈챔질!", "본신(찌가 쑥 잠김) 전에 챔질했어요 · 미끼 −1", 1.6f, Ui.Red);
                        break;
                    case SessionEventKind.StrikeLate:
                        _sound.Play(Sfx.StrikeMiss); Haptics.StrikeMiss();
                        Banner("놓쳤어요…", "미끼만 뜯겼어요 · 찌가 잠기면 바로 탭!", 1.6f, Ui.Red);
                        break;
                    case SessionEventKind.StrikeHit:
                        _sound.Play(Sfx.Strike); Haptics.StrikeHit();
                        _shake = 0.35f;
                        Banner((StrikeResult)e.Value == StrikeResult.Perfect ? "챔질 PERFECT!" : "챔질!", _s.StrikeCombo > 1 ? "챔질 콤보 ×" + _s.StrikeCombo : "걸었다!", 1.0f, Ui.Gold);
                        break;
                    case SessionEventKind.HitCut:
                        _under.Begin(_s.Hooked, _pal);
                        _scenery.Clear(); // 컷 동안은 물 위 풍경을 숨김 (끝나면 다시 만듦)
                        break;
                    case SessionEventKind.FightStart:
                        _under.End();
                        _scenery.Build(_s.Spot, _pal, _s.Water);
                        Atmosphere.Apply(_pal);
                        break;
                    case SessionEventKind.Fight: OnFightEvent(e.Fight); break;
                    case SessionEventKind.GuessMade: _sound.Play(Sfx.Ui); Haptics.Ui(); break;
                    case SessionEventKind.NetStart:
                        _surfaceFish.Show(_s.Hooked.Species, (float)_s.Hooked.LengthCm / 100f, true);
                        _surfaceFish.SetSilhouetteColor(new Color(0.05f, 0.05f, 0.07f));
                        _surfaceFish.SetWiggle(0.15f, 14f);
                        Banner("수면 위로!", "원이 겹칠 때 떠!", 1.2f, Ui.Teal);
                        break;
                    case SessionEventKind.NetMiss:
                        _sound.Play(Sfx.Splash, 0.7f); Haptics.Splash();
                        _scenery.Splash(SurfaceFishPos(), 8, 0.8f);
                        Banner("헛손질!", "다시 한 번!", 0.7f, Color.white);
                        break;
                    case SessionEventKind.NetScoop:
                        _sound.Play(Sfx.NetScoop); Haptics.NetScoop();
                        _scenery.Splash(SurfaceFishPos(), 14, 1f);
                        break;
                    case SessionEventKind.NetEscape:
                        _surfaceFish.Hide();
                        break;
                    case SessionEventKind.Reveal:
                        _surfaceFish.Hide();
                        _revealFish.Show(_s.LastCatch.Species, 1f, false);
                        _revealFish.SetWiggle(0.06f, 9f);
                        _revealT = 0;
                        _stampAt = e.Value == 1 ? _time + 0.9f : -1;
                        _sound.Play(Sfx.Reveal); Haptics.Reveal();
                        for (int k = 0; k < 40; k++)
                            _glow.Emit(RevealPos() + Random.insideUnitSphere * 0.3f, Random.insideUnitSphere * 0.8f + Vector3.up * 0.4f, 0.04f, 0.0f, Random.Range(0.6f, 1.4f), new Color(1f, 0.85f, 0.45f, 0.9f) * 2f, -0.3f, 1.5f);
                        Save();
                        break;
                    case SessionEventKind.Lost:
                        _surfaceFish.Hide();
                        var why = (FightOutcome)e.Value;
                        if (why == FightOutcome.LineBreak || why == FightOutcome.SpoolOut) { _sound.Play(Sfx.LineSnap); Haptics.LineBreak(); _shake = 0.4f; }
                        else { _sound.Play(Sfx.StrikeMiss); Haptics.StrikeMiss(); }
                        break;
                    case SessionEventKind.ChumThrown:
                        var cp = FloatWorld();
                        for (int k = 0; k < 24; k++) _fx.Emit(cp + new Vector3(Random.Range(-1.5f, 1.5f), 0.05f, Random.Range(-1.5f, 1.5f)), Vector3.zero, 0.15f, 0.35f, 2.5f, new Color(0.9f, 0.6f, 0.4f, 0.8f), 0, 0, true);
                        _sound.Play(Sfx.Splash, 0.4f, 1.4f);
                        Banner("밑밥!", "고기가 모여요 · 입질 ×1.5", 1.2f, new Color(1f, 0.7f, 0.4f));
                        break;
                    case SessionEventKind.DayEnd:
                        _sound.Play(Sfx.Coin);
                        _revealFish.Hide();
                        break;
                }
            }
            ev.Clear();
        }

        private void OnFightEvent(FightEvent f)
        {
            switch (f.Kind)
            {
                case FightEventKind.DashStart: Haptics.Dash(); _shake = 0.2f; break;
                case FightEventKind.TensionDanger: Haptics.StrikeMiss(); break;
                case FightEventKind.JumpStart:
                    _jumpT = 0; Haptics.JumpEvent(); _sound.Play(Sfx.JumpSplash);
                    _surfaceFish.Show(_s.Hooked.Species, (float)_s.Hooked.LengthCm / 100f, true);
                    _surfaceFish.SetSilhouetteColor(new Color(0.04f, 0.035f, 0.05f));
                    _surfaceFish.SetWiggle(0.18f, 22f);
                    _scenery.Splash(_fishPt, 16, 1.2f);
                    break;
                case FightEventKind.JumpSuccess: Banner("바늘털이 버티기 성공!", "물고기 체력 −25%", 1.2f, Ui.Teal); _sound.Play(Sfx.CastGood); break;
                case FightEventKind.JumpFail: Banner("바늘이 흔들려요!", "다음엔 바로 손을 떼세요", 1.2f, Ui.Red); break;
                case FightEventKind.SharkWarn: Haptics.SharkWarn(); _sound.Play(Sfx.SharkDrone); break;
                case FightEventKind.SharkTap: Haptics.SharkTap(); _sound.Play(Sfx.Tap, 0.6f, 0.8f + _s.FightSim.SharkTaps * 0.03f); break;
                case FightEventKind.SharkSuccess: Banner("상어를 따돌렸다!", "스릴 보너스 +" + C.SharkThrillGold + "G", 1.6f, Ui.Gold); _sound.Play(Sfx.Coin); break;
                case FightEventKind.SharkFail: Banner("상어에게 물렸어요…", "반쪽만 회수 (도감 등록은 돼요)", 1.8f, Ui.Red); Haptics.LineBreak(); _scenery.Splash(_fishPt, 24, 1.4f); break;
            }
        }

        private void Banner(string title, string sub, float seconds, Color c)
        {
            _banner = title; _bannerSub = sub; _bannerUntil = _time + seconds; _bannerColor = c;
        }

        // ───────────── 연출 ─────────────

        private Vector3 FloatWorld() => new Vector3((float)_s.FloatX, 0, (float)_s.FloatZ);

        private Vector3 FishWorld()
        {
            var f = _s.FightSim;
            var dir = new Vector3((float)_s.FloatX, 0, (float)_s.FloatZ);
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
            var perp = new Vector3(dir.z, 0, -dir.x);
            return dir * (float)f.Distance + perp * (float)f.FishLateral * Mathf.Clamp01((float)f.Distance / 8f);
        }

        private Vector3 SurfaceFishPos()
        {
            float off = (float)_s.NetLanding.FishOffset;
            return new Vector3(0.25f + off * 1.0f, 0.02f, 3.1f);
        }

        private Vector3 RevealPos() => _cam.transform.position + _cam.transform.forward * 1.25f + Vector3.down * 0.08f;

        private void UpdateVisuals(float dt)
        {
            float t = _time;
            bool trip = _screen == Screen2.Trip;
            var phase = trip ? _s.Phase : Phase.Map;

            _scenery.Tick(t, dt, trip ? _s.Water : null);
            _gullIn -= dt;
            if (_gullIn <= 0 && _pal.Night < 0.5f) { _gullIn = Random.Range(4f, 9f); _sound.Play(Sfx.Gull, 0.5f, Random.Range(0.9f, 1.15f)); }

            if (_under.Active)
            {
                _under.Tick(dt, _cam, t);
                _tackle.FloatVisible = false;
                return;
            }

            // 카메라: 배 위 1인칭. 바라보는 곳을 단계에 맞춰 부드럽게.
            Vector3 look;
            float raise = 0.35f, tension = 0.08f;

            CastJudge.Preview(_s.AimAngle, _s.AimPower, _s.WindX, C, out double px, out double pz);
            var aimPt = new Vector3((float)px, 0, (float)pz);

            switch (phase)
            {
                case Phase.Map:
                    look = new Vector3(Mathf.Sin(t * 0.05f) * 6, 2.5f, 40);
                    _tackle.FloatVisible = true;
                    _tackle.TickRod(dt, new Vector3(0.5f, 0, 10), 0.3f, 0.05f, new Vector3(0.6f, 0, 6));
                    _tackle.PlaceFloat(_tackle.RodTip + Vector3.down * 0.9f, Mathf.Sin(t * 1.3f) * 0.1f, 0);
                    _tackle.TickLine(_tackle.RodTip + Vector3.down * 0.75f, 0.02f);
                    break;
                case Phase.Aim:
                case Phase.CastRing:
                    look = aimPt * 0.55f + new Vector3(0, 0.2f, 6);
                    raise = phase == Phase.CastRing ? 0.95f : 0.55f + (float)_s.AimPower * 0.25f;
                    _tackle.TickRod(dt, aimPt, raise, 0.05f, aimPt);
                    var dangle = _tackle.RodTip + Vector3.down * 0.9f + new Vector3(0, 0, Mathf.Sin(t * 2) * 0.03f);
                    _tackle.FloatVisible = true;
                    _tackle.PlaceFloat(dangle, Mathf.Sin(t * 2.1f) * 0.15f, 0);
                    _tackle.TickLine(dangle + Vector3.up * 0.15f, 0.02f);
                    // 조준점 표시 (수면 위 금색 링) — 파티클 대신 매 프레임 짧은 고리
                    if (phase == Phase.Aim && Mathf.Repeat(t, 0.25f) < dt)
                        _ripples.Emit(aimPt + Vector3.up * 0.04f, Vector3.zero, 1.4f, 2.0f, 0.5f, new Color(1f, 0.8f, 0.35f, 0.8f), 0, 0, true);
                    break;
                case Phase.Flight:
                    {
                        float k = Mathf.Clamp01((float)(_s.PhaseTime / _s.LastCast.FlightTime));
                        var from = _tackle.RodTip;
                        var to = FloatWorld();
                        var p = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * (2.5f + to.magnitude * 0.12f);
                        look = to * 0.6f + new Vector3(0, 0.3f, 4);
                        _tackle.TickRod(dt, to, Mathf.Lerp(0.95f, 0.3f, Mathf.Clamp01(k * 3)), 0.02f, to);
                        _tackle.FloatVisible = true;
                        _tackle.PlaceFloat(p, k * 2, 0);
                        _tackle.TickLine(p, 0.2f + k * 0.6f);
                        break;
                    }
                case Phase.Waiting:
                case Phase.Biting:
                case Phase.StrikeMiss:
                    {
                        var fp = FloatWorld();
                        float sink = (float)_s.FloatSink;
                        float settle = phase == Phase.Waiting ? Mathf.Clamp01((float)_s.PhaseTime / (float)C.SettleTime) : 1;
                        float wy = Waves.Height(fp.x, fp.z, t);
                        float tilt = phase == Phase.Waiting ? (1 - settle) * 1.2f : sink * 0.6f * Mathf.Sin(t * 30);
                        _tackle.FloatVisible = phase != Phase.StrikeMiss || _s.PhaseTime < 0.2f;
                        _tackle.PlaceFloat(new Vector3(fp.x, wy - 0.05f, fp.z), tilt, sink);
                        look = fp * 0.8f + new Vector3(0, 0.4f, 0);
                        raise = phase == Phase.StrikeMiss ? 1f : 0.3f;
                        tension = 0.06f + sink * 0.3f;
                        _tackle.TickRod(dt, fp, raise, tension, fp);
                        _tackle.TickLine(_tackle.FloatPos + Vector3.up * 0.45f, Mathf.Lerp(0.9f, 0.3f, sink));
                        SampleSink(dt, sink);
                        break;
                    }
                case Phase.Fight:
                    {
                        var f = _s.FightSim;
                        _fishPt = FishWorld();
                        look = Vector3.Lerp(new Vector3(0, 0.5f, 12), _fishPt, 0.55f) + Vector3.up * 0.5f;
                        _tackle.TickRod(dt, _fishPt, 0.75f, (float)f.Tension, _fishPt);
                        // 찌는 물고기 쪽으로 끌려가며 반쯤 잠김
                        _tackle.FloatVisible = true;
                        _tackle.PlaceFloat(_fishPt + Vector3.up * Waves.Height(_fishPt.x, _fishPt.z, t), Mathf.Sin(t * 12) * 0.4f, 0.55f);
                        _tackle.TickLine(_fishPt + Vector3.up * 0.1f, Mathf.Lerp(1.2f, 0.0f, Mathf.Clamp01((float)f.Tension * 1.3f)));
                        // 물고기가 째는 자리: 물결·물보라
                        if (Random.value < dt * (f.Dashing ? 14 : 4)) _scenery.Ripple(_fishPt, 0.3f, 1.6f + (float)_s.Hooked.LengthCm / 60f, 1.0f, 0.6f);
                        if (f.Dashing && Random.value < dt * 10) _scenery.Splash(_fishPt, 3, 0.6f);
                        if (_jumpT >= 0) TickJump(dt);
                        break;
                    }
                case Phase.Net:
                    {
                        var sp = SurfaceFishPos();
                        look = new Vector3(0.2f, 0, 3) + Vector3.up * 0.2f;
                        _surfaceFish.Root.position = sp + Vector3.up * (Waves.Height(sp.x, sp.z, t) - 0.03f);
                        _surfaceFish.Root.rotation = Quaternion.Euler(0, 90 + Mathf.Sin(t * 5) * 25, Mathf.Sin(t * 9) * 15 + 90);
                        _tackle.TickRod(dt, sp, 0.95f, 0.6f, sp);
                        _tackle.FloatVisible = false;
                        _tackle.TickLine(sp + Vector3.up * 0.05f, 0.05f);
                        if (Random.value < dt * 6) _scenery.Splash(sp, 2, 0.5f);
                        break;
                    }
                case Phase.Reveal:
                    {
                        _revealT += dt;
                        var rp = RevealPos();
                        float lift = Mathf.SmoothStep(0, 1, Mathf.Clamp01(_revealT / 0.6f));
                        var pos = Vector3.Lerp(rp + Vector3.down * 1.2f, rp, lift) + Vector3.up * Mathf.Sin(_revealT * 2) * 0.02f;
                        float len = 0.62f;
                        _revealFish.Root.localScale = Vector3.one * len;
                        _revealFish.Root.position = pos;
                        _revealFish.Root.rotation = Quaternion.LookRotation(-_cam.transform.forward) * Quaternion.Euler(0, 90 + Mathf.Sin(_revealT * 1.3f) * 25, 18 + Mathf.Sin(_revealT * 2.7f) * 5);
                        look = new Vector3(0, 1.4f, 10);
                        var mouth = pos + _revealFish.Root.rotation * (Vector3.right * 0.5f * len);
                        _tackle.TickRod(dt, mouth + Vector3.forward * 2, 1f, 0.35f, mouth);
                        _tackle.FloatVisible = false;
                        _tackle.TickLine(mouth, 0.0f);
                        if (Random.value < dt * 12)
                            _glow.Emit(pos + Random.insideUnitSphere * 0.35f, Vector3.up * 0.1f, 0.03f, 0, 0.8f, new Color(1f, 0.85f, 0.5f, 0.8f) * 1.5f, 0, 0);
                        if (_stampAt > 0 && _time >= _stampAt) { _stampAt = -1; _sound.Play(Sfx.Stamp); Haptics.Register(); _sound.Play(Sfx.Coin, 0.7f); }
                        break;
                    }
                default: // Lost, DayEnd
                    look = new Vector3(0, 1f, 25);
                    _tackle.TickRod(dt, new Vector3(0.5f, 0, 10), 0.4f, 0.02f, new Vector3(0.6f, 0, 8));
                    _tackle.FloatVisible = false;
                    _tackle.TickLine(_tackle.RodTip, 0, false);
                    _revealFish.Hide();
                    break;
            }

            if (phase != Phase.Net && phase != Phase.Fight) { if (_jumpT < 0) _surfaceFish.Hide(); }
            if (phase != Phase.Reveal) _revealFish.Hide();

            _camLook = Vector3.SmoothDamp(_camLook, look, ref _camLookVel, 0.35f, 60, dt);
            var camPos = CamPos + new Vector3(0, Mathf.Sin(t * 0.7f) * 0.025f, 0); // 배가 살짝 흔들림
            _shake = Mathf.Max(0, _shake - dt);
            if (_shake > 0) camPos += Random.insideUnitSphere * _shake * 0.06f;
            _cam.transform.position = camPos;
            var dir = (_camLook - camPos).normalized;
            float pitch = Mathf.Asin(Mathf.Clamp(dir.y, -1, 1)) * Mathf.Rad2Deg;
            pitch = Mathf.Clamp(pitch, -14f, 6f); // 하늘·수평선이 항상 보이게
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float roll = Mathf.Sin(t * 0.55f) * 0.6f;
            _cam.transform.rotation = Quaternion.Euler(-pitch, yaw, roll);
        }

        private void TickJump(float dt)
        {
            _jumpT += dt;
            float dur = 0.9f;
            float k = _jumpT / dur;
            if (k >= 1)
            {
                _jumpT = -1;
                _surfaceFish.Hide();
                _scenery.Splash(_fishPt, 18, 1.1f);
                _scenery.Ripple(_fishPt, 0.5f, 3.5f, 1.4f, 0.8f);
                _sound.Play(Sfx.Splash);
                return;
            }
            float len = (float)_s.Hooked.LengthCm / 100f;
            float h = Mathf.Sin(k * Mathf.PI) * (0.8f + len * 1.4f);
            _surfaceFish.Root.position = _fishPt + Vector3.up * (h - 0.1f);
            // 머리를 털며 솟구침 (실루엣만 보임)
            _surfaceFish.Root.rotation = Quaternion.LookRotation(_cam.transform.right) * Quaternion.Euler(0, 0, Mathf.Lerp(70, -60, k)) * Quaternion.Euler(Mathf.Sin(_jumpT * 40) * 20, 0, 0);
        }

        private void SampleSink(float dt, float sink)
        {
            _sinkSampleIn -= dt;
            if (_sinkSampleIn > 0) return;
            _sinkSampleIn = 1f / 30f;
            _sinkHistory[_sinkHead] = sink;
            _sinkHead = (_sinkHead + 1) % _sinkHistory.Length;
        }

        // ───────────── 버튼 ─────────────

        private enum Btn
        {
            None = 0, Depart, SpotPrev, SpotNext, ToDex, ToUpgrade, ToggleSfx, ToggleBgm, ToggleHaptics, Back,
            Chum, ReelIn, EndDay, DepthUp, DepthDown, SonarDrag, Guess0, Guess1, Guess2, Guess3,
            Settle, AgainSameSpot, ToMap, OpenBottle, UpFinder, UpReel, UpRod, UpBoat, DexClose,
            Spot0 = 100, Dex0 = 200,
        }

        private void OnButton(Btn b)
        {
            _sound.Play(Sfx.Ui); Haptics.Ui();
            int bi = (int)b;
            if (bi >= (int)Btn.Spot0 && bi < (int)Btn.Spot0 + Catalog.Spots.Length) { _mapSel = bi - (int)Btn.Spot0; PreviewSpot(Catalog.Spots[_mapSel]); return; }
            if (bi >= (int)Btn.Dex0 && bi < (int)Btn.Dex0 + Catalog.AllSpecies.Length) { _dexSel = bi - (int)Btn.Dex0; return; }
            switch (b)
            {
                case Btn.Depart:
                    var spot = Catalog.Spots[_mapSel];
                    if (_profile.IsUnlocked(spot)) StartTrip(spot);
                    break;
                case Btn.ToDex: _screen = Screen2.Dex; _dexSel = -1; _icons.EnsureRendered(); break;
                case Btn.ToUpgrade: _screen = Screen2.Upgrade; break;
                case Btn.Back:
                    if (_screen == Screen2.Dex && _dexSel >= 0) { _dexSel = -1; break; }
                    _screen = _s.Phase == Phase.DayEnd ? Screen2.Trip : Screen2.Map;
                    break;
                case Btn.DexClose: _dexSel = -1; break;
                case Btn.ToggleSfx: _sound.ToggleSfx(); break;
                case Btn.ToggleBgm: _sound.ToggleBgm(); break;
                case Btn.ToggleHaptics: Haptics.Enabled = !Haptics.Enabled; break;
                case Btn.Chum: _s.ThrowChum(); break;
                case Btn.ReelIn: _s.ReelIn(); break;
                case Btn.EndDay: _s.EndDay(); break;
                case Btn.DepthUp: _s.SetRigDepth(_s.RigDepth - 0.5); break;
                case Btn.DepthDown: _s.SetRigDepth(_s.RigDepth + 0.5); break;
                case Btn.Guess0: case Btn.Guess1: case Btn.Guess2: case Btn.Guess3:
                    _s.Guess(bi - (int)Btn.Guess0); break;
                case Btn.OpenBottle: _bottleOpened = true; _sound.Play(Sfx.Reveal, 0.6f); break;
                case Btn.Settle:
                    if (_settledGold < 0) { _settledGold = _s.Settle(); _sound.Play(Sfx.Coin); Save(); }
                    break;
                case Btn.AgainSameSpot:
                    if (_settledGold < 0) _settledGold = _s.Settle();
                    StartTrip(_s.Spot);
                    break;
                case Btn.ToMap:
                    if (_s.Phase == Phase.DayEnd && _settledGold < 0) _settledGold = _s.Settle();
                    Save();
                    _s.BackToMap();
                    _screen = Screen2.Map;
                    PreviewSpot(Catalog.Spots[_mapSel]);
                    break;
                case Btn.UpFinder: Upgrade(Gear.Finder); break;
                case Btn.UpReel: Upgrade(Gear.Reel); break;
                case Btn.UpRod: Upgrade(Gear.Rod); break;
                case Btn.UpBoat: Upgrade(Gear.Boat); break;
            }
        }

        private void Upgrade(Gear g)
        {
            if (_profile.TryUpgrade(g)) { _sound.Play(Sfx.Coin); Haptics.Register(); Save(); }
            else { _sound.Play(Sfx.StrikeMiss); Haptics.StrikeMiss(); }
        }
    }
}
