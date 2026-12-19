using PenguinDash.Art;
using PenguinDash.Audio;
using PenguinDash.Controls;
using PenguinDash.Core;
using PenguinDash.Feedback;
using PenguinDash.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PenguinDash
{
    /// <summary>
    /// 씬에 이 컴포넌트 하나만 두면 카메라·조명·트랙·펭귄·하늘·사운드·HUD를 전부 코드로 만듭니다.
    /// 흐름: 입력 → 코어 세션(1/120s 고정 스텝) → 이벤트(소리·햅틱·파티클) → 보간 렌더.
    /// </summary>
    public sealed class PenguinDashGame : MonoBehaviour
    {
        const string PrefSteering = "pd.steering.v2"; // v2: 기본값을 자유 조향으로 바꾸며 키 변경

        private GameSession _session;
        private Camera _cam;
        private Light _sun;
        private PenguinRig _penguin;
        private TrackView _track;
        private SkyView _sky;
        private Fx _fx;
        private SoundManager _audio;
        private TouchControls _controls;
        private GameHud _hud;

        private ZoneTheme _theme, _themeFrom, _themeTo;
        private float _themeT = 1f;
        private GameWorld _lastWorld;
        private GamePhase _lastPhase;
        private float _gameOverAt;

        // 카메라 추적 상태
        private float _camX, _camXVel, _camY, _camYVel, _shake, _fov, _fovVel;

        private void Awake()
        {
            // 화면 주사율에 맞춤 (iPhone 16e 60Hz, ProMotion 기기 120Hz)
            Application.targetFrameRate = Mathf.Max(60, Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value));
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            QualitySettings.vSyncCount = 0;

            var steering = (SteeringMode)PlayerPrefs.GetInt(PrefSteering, (int)SteeringMode.Drag);
            _session = new GameSession(GameConfig.Standard, (ulong)System.DateTime.Now.Ticks, steering);
            _controls = new TouchControls { Mode = steering };
            _hud = new GameHud();

            BuildCameraAndLights();
            var world = Shapes.Group("World", transform);
            _sky = new SkyView(world);
            _track = new TrackView(world);
            _penguin = new PenguinRig(world);
            _fx = new Fx(world, _cam.transform);
            _audio = new SoundManager(gameObject);

            _theme = Palette.Zones[0];
            ApplyTheme(_theme);
            _lastWorld = _session.World;
            _lastPhase = _session.Phase;
        }

        private void Start() => _audio.PlayBgm(BgmTrack.Main);

        private void BuildCameraAndLights()
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(transform, false);
            _cam = camGo.AddComponent<Camera>();
            _cam.fieldOfView = _fov = 60f;
            _cam.nearClipPlane = 0.3f;
            _cam.farClipPlane = 800f;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.AddComponent<AudioListener>();
            var camData = _cam.GetUniversalAdditionalCameraData();
            // 빌드에서 후처리 셰이더가 빠졌으면(셰이더 스트리핑) 후처리를 끄고 그냥 그린다 → 검은 화면 방지
            var uber = Shader.Find("Hidden/Universal Render Pipeline/UberPost");
            bool postFxAvailable = uber != null && uber.isSupported;
            camData.renderPostProcessing = postFxAvailable;
            if (!postFxAvailable) Debug.LogWarning("[PenguinDash] UberPost 셰이더가 빌드에 없어 후처리(블룸)를 끕니다.");
            camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(transform, false);
            sunGo.transform.rotation = Quaternion.Euler(38f, -28f, 0f);
            _sun = sunGo.AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.shadows = LightShadows.Soft;
            _sun.shadowStrength = 0.55f;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 300f;

            // 블룸: 젤리 광택·오로라가 은은하게 번지게. 톤매핑은 사탕색이 바래지 않게 Neutral.
            // 씬에 에디터가 만든 볼륨(PenguinDash PostFX)이 있으면 그것을 쓴다(빌드 스트리핑이 후처리 셰이더를 남기도록).
            if (FindAnyObjectByType<Volume>() != null) return;
            var volGo = new GameObject("PostFX");
            volGo.transform.SetParent(transform, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.65f);
            bloom.threshold.Override(0.95f);
            bloom.scatter.Override(0.65f);
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.18f);
            vol.profile = profile;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            float now = Time.unscaledTime;
            var phase = _session.Phase;

            _hud.Layout(phase);
            _controls.Mode = _session.Steering;
            _controls.Poll(_session, phase == GamePhase.Running);
            HandleTaps(phase, now);

            _session.Advance(dt);
            var world = _session.World;

            if (!ReferenceEquals(world, _lastWorld))
            {
                _lastWorld = world;
                StartThemeBlend(0, 0.4f); // 새 판은 Zone 1 하늘로
            }
            ProcessEvents(world, now);
            if (_session.Phase != _lastPhase) OnPhaseChanged(_lastPhase, _session.Phase, now);
            _lastPhase = _session.Phase;

            Render(world, dt, now);
            world.ClearFrameEvents();
        }

        private void HandleTaps(GamePhase phase, float now)
        {
            if (!_controls.TapReleased) return;
            var pointer = Pointer.current;
            var pos = pointer != null ? pointer.position.ReadValue() : Vector2.zero;
            switch (_hud.HitTest(pos, phase))
            {
                case HudButton.ToggleSteering:
                    var next = _session.Steering == SteeringMode.Swipe ? SteeringMode.Drag : SteeringMode.Swipe;
                    _session.SetSteering(next);
                    PlayerPrefs.SetInt(PrefSteering, (int)next);
                    _audio.Play(Sfx.LaneSwitch);
                    return;
                case HudButton.ToggleBgm:
                    _audio.SetBgm(!_audio.BgmOn);
                    return;
                case HudButton.ToggleSfx:
                    _audio.SetSfx(!_audio.SfxOn);
                    _audio.Play(Sfx.LaneSwitch);
                    return;
                case HudButton.ToggleHaptics:
                    Haptics.Enabled = !Haptics.Enabled;
                    Haptics.Medium();
                    return;
                case HudButton.Pause:
                    _session.Send(GameEvent.Pause);
                    return;
                case HudButton.ToTitle:
                    _session.Send(GameEvent.ReturnToTitle);
                    return;
            }

            switch (phase)
            {
                case GamePhase.Ready:
                    _session.Send(GameEvent.Start);
                    break;
                case GamePhase.Paused:
                    _session.Send(GameEvent.Resume);
                    break;
                case GamePhase.GameOver:
                    // 결과를 0.35초는 보여 주고, 그 뒤 원탭 즉시 리트라이 (GDD: 1초 이내)
                    if (now - _gameOverAt > 0.35f) _session.Send(GameEvent.Retry);
                    break;
            }
        }

        private void OnPhaseChanged(GamePhase from, GamePhase to, float now)
        {
            switch (to)
            {
                case GamePhase.Running:
                    _audio.Duck(false);
                    _audio.PlayBgm(BgmTrack.Main); // M2: 피버 발동 시 BgmTrack.Fever로 0.35초 크로스페이드
                    break;
                case GamePhase.GameOver:
                    _gameOverAt = now;
                    _audio.Duck(true);
                    _controls.Cancel();
                    break;
                case GamePhase.Paused:
                    _audio.Duck(true);
                    break;
                case GamePhase.Ready:
                    _audio.Duck(false);
                    break;
            }
        }

        private void ProcessEvents(GameWorld world, float now)
        {
            var p = world.Player;
            var feet = new Vector3(TrackView.LaneToX(p.LateralX), (float)p.Height, 0f);
            var actions = world.PlayerActions;
            for (int i = 0; i < actions.Count; i++)
            {
                switch (actions[i])
                {
                    // sound-guide §2.1 SFX ↔ 햅틱 매핑
                    case PlayerAction.LaneChange: _audio.Play(Sfx.LaneSwitch, 0.6f, 0.06f); Haptics.Soft(); break;
                    case PlayerAction.Jump: _audio.Play(Sfx.Jump, 0.75f); Haptics.Soft(); _penguin.OnJump(); _fx.JumpPuff(feet); break;
                    case PlayerAction.DoubleJump: _audio.Play(Sfx.DoubleJump, 0.75f); Haptics.Light(); _penguin.OnDoubleJump(); _fx.JumpPuff(feet); break;
                    case PlayerAction.Slide: _audio.Play(Sfx.Slide, 0.85f); Haptics.Medium(); break;
                    case PlayerAction.Dive: break; // 급강하는 착지 슬라이드 소리로 이어짐 (가이드에 별도 SFX 없음)
                    case PlayerAction.Land: _penguin.OnLand(); break;
                }
            }

            var events = world.Events;
            for (int i = 0; i < events.Count; i++)
            {
                var e = events[i];
                switch (e.Type)
                {
                    case WorldEventType.Collected:
                    {
                        var pos = new Vector3(TrackView.LaneToX((int)e.Lane), (float)e.Height + 0.45f, 0.6f);
                        if (e.Kind.IsItem())
                        {
                            OnItem(e.Kind, pos, now);
                        }
                        else if (e.Kind == TrackObjectKind.FishJelly)
                        {
                            _audio.PlayJelly(now);
                            Haptics.Light();
                            _fx.Sparkle(pos, Palette.Candy[e.ObjectId % Palette.Candy.Length]);
                        }
                        else
                        {
                            _audio.Play(Sfx.GoldAnchovy, 0.9f, 0f);
                            Haptics.Light();
                            _fx.Sparkle(pos, Palette.Gold, 24);
                        }
                        break;
                    }
                    case WorldEventType.Hit:
                        _audio.Play(Sfx.Hit, 1f);
                        Haptics.Error();
                        _shake = 0.12f; // GDD 흔들림 4pt/0.12s 에 해당하는 3D 진폭
                        _fx.IceShatter(feet + Vector3.up * 0.8f);
                        break;
                    case WorldEventType.ZoneEntered:
                        _audio.Play(Sfx.Checkpoint, 0.9f, 0f); // 500m 기지 돌파 = 구역 진입
                        Haptics.Success();
                        _hud.ShowBanner(SpeedCurve.Zones[e.ZoneIndex].Name, now);
                        StartThemeBlend(e.ZoneIndex, 2.2f);
                        break;
                }
            }
        }

        private void OnItem(TrackObjectKind kind, Vector3 pos, float now)
        {
            switch (kind)
            {
                case TrackObjectKind.BoostPad:
                    _audio.Play(Sfx.DoubleJump, 0.9f, 0f);
                    Haptics.Medium();
                    _fx.Sparkle(pos, new Color(0.36f, 0.95f, 1f), 22);
                    _fovKick = 7f;
                    _hud.ShowBanner("가속!", now);
                    break;
                case TrackObjectKind.Magnet:
                    _audio.Play(Sfx.IceStar, 0.9f, 0f);
                    Haptics.Medium();
                    _fx.Sparkle(pos, new Color(1f, 0.25f, 0.4f), 22);
                    _hud.ShowBanner("자석!", now);
                    break;
                case TrackObjectKind.Propeller:
                    _audio.Play(Sfx.IceStar, 0.9f, 0f);
                    Haptics.Medium();
                    _fx.Sparkle(pos, new Color(1f, 0.85f, 0.3f), 22);
                    _hud.ShowBanner("프로펠러 모자!", now);
                    break;
            }
        }

        private float _fovKick;
        private float _flyHeight, _flyVel;
        private float _themeDuration = 1f;

        private void StartThemeBlend(int zone, float duration)
        {
            _themeFrom = _theme;
            _themeTo = Palette.Zones[Mathf.Clamp(zone, 0, Palette.Zones.Length - 1)];
            _themeT = 0f;
            _themeDuration = duration;
        }

        private void ApplyTheme(in ZoneTheme t)
        {
            _sky.ApplyTheme(t);
            _track.ApplyTheme(t);
            _cam.backgroundColor = t.Fog;
            RenderSettings.fogColor = t.Fog;
            RenderSettings.ambientSkyColor = t.SkyMid;
            RenderSettings.ambientEquatorColor = t.SkyHorizon;
            RenderSettings.ambientGroundColor = t.Snow * 0.55f;
            _sun.color = t.Sun;
            _sun.intensity = t.SunIntensity;
        }

        private void Render(GameWorld world, float dt, float now)
        {
            if (_themeT < 1f)
            {
                _themeT = Mathf.Min(1f, _themeT + dt / _themeDuration);
                float s = _themeT * _themeT * (3 - 2 * _themeT);
                _theme = ZoneTheme.Lerp(_themeFrom, _themeTo, s);
                ApplyTheme(_theme);
            }

            // 고정 스텝 사이 보간 → 60/120Hz 어디서나 매끈
            _audio.Tick(dt);

            float a = _session.Phase == GamePhase.Running ? Mathf.Clamp01((float)_session.InterpolationAlpha) : 1f;
            var p = world.Player;
            double distance = world.PrevDistance + (world.Distance - world.PrevDistance) * a;
            float lateral = (float)(world.PrevLateralX + (p.LateralX - world.PrevLateralX) * a);
            float height = (float)(world.PrevHeight + (p.Height - world.PrevHeight) * a);
            // 프로펠러 모자: 저공 비행 높이로 부드럽게 떠오름 (판정은 코어가 "지면 장애물 무시"로 처리)
            _flyHeight = Mathf.SmoothDamp(_flyHeight, world.IsFlying ? (float)world.Config.PropellerHeight : 0f, ref _flyVel, 0.18f, Mathf.Infinity, dt);
            height += _flyHeight;
            float x = TrackView.LaneToX(lateral);
            float speed = _session.Phase == GamePhase.Running ? (float)world.Speed : 0f;
            float latVel = _session.Phase == GamePhase.Running ? (float)p.LateralVelocity : 0f;

            _track.Sync(world, distance, now);

            bool blink = world.IsInvincible && ((int)(now * 14f) & 1) == 0;
            float animSpeed = _session.Phase == GamePhase.Ready ? 6f : speed;
            _penguin.Tick(dt, now, new Vector3(x, height, 0f), latVel, p.IsGrounded && !world.IsFlying, p.IsSliding, blink, animSpeed);
            _penguin.TickItems(now, world.IsFlying, world.MagnetRemaining > 0);
            _fx.TickSpray(new Vector3(x, 0.05f, -0.3f), p.IsGrounded && speed > 0, p.IsSliding, speed);

            // 체이스 카메라: 펭귄 뒤 위쪽, 좌우는 늦게 따라가며 살짝 기울어 속도감
            // 어지럽지 않게: 좌우는 펭귄의 35%만 천천히 따라가고, 높이는 점프의 20%만, 화면 기울기 없음
            _camX = Mathf.SmoothDamp(_camX, x * 0.35f, ref _camXVel, 0.22f, Mathf.Infinity, dt);
            _camY = Mathf.SmoothDamp(_camY, 3.4f + height * 0.2f, ref _camYVel, 0.3f, Mathf.Infinity, dt);
            _fovKick = Mathf.MoveTowards(_fovKick, world.BoostRemaining > 0 ? 6f : 0f, dt * 10f);
            _fov = Mathf.SmoothDamp(_fov, 58f + Mathf.Max(0, speed - 18f) * 0.25f + _fovKick, ref _fovVel, 0.35f, Mathf.Infinity, dt);
            _shake = Mathf.MoveTowards(_shake, 0f, dt * 2.5f);
            Vector3 shake = _shake > 0 ? Random.insideUnitSphere * _shake : Vector3.zero;

            var camT = _cam.transform;
            camT.localPosition = new Vector3(_camX, _camY, -7.2f) + shake;
            var look = new Vector3(_camX, 1.0f + height * 0.15f, 12f);
            camT.localRotation = Quaternion.LookRotation(look - camT.localPosition);
            _cam.fieldOfView = _fov;

            _sky.Tick(now, _camX);
        }

        private void OnGUI()
        {
            var settings = new HudSettings { Bgm = _audio.BgmOn, Sfx = _audio.SfxOn, Haptics = Haptics.Enabled };
            _hud.Draw(_session, _session.Steering, settings, Time.unscaledTime, Time.unscaledTime - _gameOverAt);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && _session.Phase == GamePhase.Running) _session.Send(GameEvent.Pause);
            _audio?.OnAppPause(paused); // 백그라운드에서 BGM 정지, 복귀 시 재개 + Ambient 세션 재적용
        }

        private void OnApplicationFocus(bool focus)
        {
            if (!focus && _session.Phase == GamePhase.Running) _session.Send(GameEvent.Pause);
        }
    }
}
