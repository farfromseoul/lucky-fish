using System.Collections.Generic;
using PenguinDash.Core;
using UnityEngine;

namespace PenguinDash.Art
{
    /// <summary>
    /// 트랙 렌더링. 펭귄은 z = 0에 고정, 세계가 -z로 흘러옵니다(부동소수 오차가 쌓이지 않음).
    /// 모든 오브젝트는 풀에서 꺼내 재사용하며 Sync는 프레임당 할당이 없습니다.
    /// </summary>
    public sealed class TrackView
    {
        public const float LaneWidth = 2.2f;
        const float StripeSpacing = 5f;
        const float BankSpacing = 7f;
        const float RenderAhead = 70f;
        const float RenderBehind = -12f;

        private readonly Transform _root;
        private readonly Transform[] _stripes;
        private readonly Transform[] _banksL, _banksR;
        private readonly Material _iceMat, _snowMat, _stripeMat;

        private readonly Dictionary<int, Transform> _active = new Dictionary<int, Transform>(256);
        private readonly Dictionary<int, TrackObjectKind> _activeKind = new Dictionary<int, TrackObjectKind>(256);
        private readonly List<int> _scratch = new List<int>(256);
        private readonly HashSet<int> _seen = new HashSet<int>();
        private readonly Stack<Transform>[] _pools;
        private GameWorld _lastWorld;

        public TrackView(Transform parent)
        {
            _root = Shapes.Group("Track", parent);
            _iceMat = Mats.Glossy(Palette.Zones[0].Ice, 0.92f);
            _snowMat = Mats.Glossy(Color.white, 0.25f);
            _stripeMat = Mats.Glossy(new Color(1, 1, 1, 1), 0.95f, 0, 0.12f);

            // 설원 바닥 + 빙판 트랙 (Plane 기본 크기 10x10)
            Shapes.Make(PrimitiveType.Plane, _root, new Vector3(0, -0.02f, 150), new Vector3(60, 1, 32), _snowMat, default, false);
            Shapes.Make(PrimitiveType.Plane, _root, new Vector3(0, 0, 150), new Vector3(0.78f, 1, 32), _iceMat, default, false);

            int stripeCount = Mathf.CeilToInt((RenderAhead - RenderBehind) / StripeSpacing) + 1;
            _stripes = new Transform[stripeCount];
            for (int i = 0; i < stripeCount; i++)
                _stripes[i] = Shapes.Make(PrimitiveType.Cube, _root, Vector3.zero, new Vector3(LaneWidth * 3.3f, 0.01f, 0.22f), _stripeMat, default, false);

            int bankCount = Mathf.CeilToInt((RenderAhead - RenderBehind) / BankSpacing) + 1;
            _banksL = new Transform[bankCount];
            _banksR = new Transform[bankCount];
            for (int i = 0; i < bankCount; i++)
            {
                _banksL[i] = Shapes.Make(PrimitiveType.Sphere, _root, Vector3.zero, Vector3.one, _snowMat);
                _banksR[i] = Shapes.Make(PrimitiveType.Sphere, _root, Vector3.zero, Vector3.one, _snowMat);
            }

            _pools = new Stack<Transform>[TrackObjectKindUtil.Count];
            for (int k = 0; k < _pools.Length; k++) _pools[k] = new Stack<Transform>();
            Prewarm(TrackObjectKind.FishJelly, 48);
            Prewarm(TrackObjectKind.GoldenAnchovy, 6);
            Prewarm(TrackObjectKind.IceHole, 10);
            Prewarm(TrackObjectKind.IceArch, 4);
            Prewarm(TrackObjectKind.BoostPad, 2);
            Prewarm(TrackObjectKind.Magnet, 2);
            Prewarm(TrackObjectKind.Propeller, 2);
        }

        public static float LaneToX(double lateral) => (float)lateral * LaneWidth;

        public void ApplyTheme(in ZoneTheme theme)
        {
            _iceMat.SetColor("_BaseColor", theme.Ice);
            _snowMat.SetColor("_BaseColor", theme.Snow);
        }

        /// <param name="distance">보간된 현재 거리(m)</param>
        public void Sync(GameWorld world, double distance, float time)
        {
            if (!ReferenceEquals(world, _lastWorld))
            {
                ReleaseAll(); // 리트라이: 새 월드는 id가 0부터 다시 시작
                _lastWorld = world;
            }

            // 빙판 줄무늬·눈더미: 거리 모듈로 위치만 갱신
            float phase = (float)(distance % StripeSpacing);
            for (int i = 0; i < _stripes.Length; i++)
                _stripes[i].localPosition = new Vector3(0, 0.012f, RenderBehind + i * StripeSpacing - phase);

            float bankPhase = (float)(distance % BankSpacing);
            long bankBase = (long)(distance / BankSpacing);
            for (int i = 0; i < _banksL.Length; i++)
            {
                float z = RenderBehind + i * BankSpacing - bankPhase;
                long n = bankBase + i; // 같은 눈더미는 같은 모양을 유지
                float s = 1.6f + Hash01(n) * 1.6f;
                _banksL[i].localPosition = new Vector3(-LaneWidth * 2.1f - Hash01(n * 7) * 1.5f, 0.1f, z);
                _banksL[i].localScale = new Vector3(s * 1.4f, s * 0.6f, s * 1.8f);
                float s2 = 1.6f + Hash01(n * 13) * 1.6f;
                _banksR[i].localPosition = new Vector3(LaneWidth * 2.1f + Hash01(n * 3) * 1.5f, 0.1f, z);
                _banksR[i].localScale = new Vector3(s2 * 1.4f, s2 * 0.6f, s2 * 1.8f);
            }

            // 트랙 오브젝트
            _seen.Clear();
            var objects = world.Objects;
            for (int i = 0; i < objects.Count; i++)
            {
                var o = objects[i];
                float z = (float)(o.Distance - distance);
                if (z > RenderAhead || z < RenderBehind) continue;
                if (!_active.TryGetValue(o.Id, out var t))
                {
                    t = Take(o.Kind);
                    _active[o.Id] = t;
                    _activeKind[o.Id] = o.Kind;
                }
                _seen.Add(o.Id);
                Place(t, o, z, time);
            }

            _scratch.Clear();
            foreach (var kv in _active) if (!_seen.Contains(kv.Key)) _scratch.Add(kv.Key);
            for (int i = 0; i < _scratch.Count; i++) Release(_scratch[i]);
        }

        private static void Place(Transform t, in TrackObject o, float z, float time)
        {
            float x = o.Lane.HasValue ? LaneToX((int)o.Lane.Value) : 0f;
            // 지평선에서 갑자기 튀어나오지 않게 멀리서는 작게 시작해 커짐
            float grow = Mathf.Clamp01((RenderAhead - z) / 12f);
            t.localScale = new Vector3(grow, grow, grow);
            switch (o.Kind)
            {
                case TrackObjectKind.FishJelly:
                {
                    float bob = Mathf.Sin(time * 4f + o.Id * 0.7f) * 0.12f;
                    t.localPosition = new Vector3(x, (float)o.Height + 0.45f + bob, z);
                    t.localRotation = Quaternion.Euler(0, Mathf.Sin(time * 3f + o.Id) * 25f, Mathf.Sin(time * 5f + o.Id) * 8f);
                    break;
                }
                case TrackObjectKind.GoldenAnchovy:
                    t.localPosition = new Vector3(x, (float)o.Height + 0.3f, z);
                    t.localRotation = Quaternion.Euler(0, time * 240f, 0);
                    break;
                case TrackObjectKind.IceHole:
                    t.localPosition = new Vector3(x, 0.006f, z + (float)o.Kind.Length() * 0.5f);
                    break;
                case TrackObjectKind.BoostPad:
                    t.localPosition = new Vector3(x, 0.01f, z);
                    break;
                case TrackObjectKind.Magnet:
                case TrackObjectKind.Propeller:
                    t.localPosition = new Vector3(x, (float)o.Height + 0.2f + Mathf.Sin(time * 3f + o.Id) * 0.15f, z);
                    t.localRotation = Quaternion.Euler(0, time * 120f, 0);
                    break;
                default: // IceArch
                    t.localPosition = new Vector3(0, 0, z + 0.5f);
                    break;
            }
        }

        private Transform Take(TrackObjectKind kind)
        {
            var pool = _pools[(int)kind];
            var t = pool.Count > 0 ? pool.Pop() : Build(kind);
            t.gameObject.SetActive(true);
            return t;
        }

        private void Release(int id)
        {
            var t = _active[id];
            var kind = _activeKind[id];
            t.gameObject.SetActive(false);
            _pools[(int)kind].Push(t);
            _active.Remove(id);
            _activeKind.Remove(id);
        }

        private void ReleaseAll()
        {
            _scratch.Clear();
            foreach (var kv in _active) _scratch.Add(kv.Key);
            for (int i = 0; i < _scratch.Count; i++) Release(_scratch[i]);
        }

        private void Prewarm(TrackObjectKind kind, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var t = Build(kind);
                t.gameObject.SetActive(false);
                _pools[(int)kind].Push(t);
            }
        }

        private int _candyIndex;

        private Transform Build(TrackObjectKind kind)
        {
            switch (kind)
            {
                case TrackObjectKind.FishJelly: return BuildFish(Palette.Candy[_candyIndex++ % Palette.Candy.Length], 1f, 0f);
                case TrackObjectKind.GoldenAnchovy: return BuildFish(Palette.Gold, 0.8f, 0.85f);
                case TrackObjectKind.IceHole: return BuildHole();
                case TrackObjectKind.BoostPad: return BuildBoostPad();
                case TrackObjectKind.Magnet: return BuildMagnet(_root);
                case TrackObjectKind.Propeller: return BuildPropellerHat(_root, out _);
                default: return BuildArch();
            }
        }

        /// <summary>통통한 사탕 생선 젤리: 몸통 + 꼬리 + 지느러미 + 반짝이 하이라이트 + 눈.</summary>
        private Transform BuildFish(Color color, float size, float metallic)
        {
            var root = Shapes.Group("Fish", _root);
            var body = Mats.Glossy(color, 0.95f, metallic, metallic > 0 ? 0.35f : 0.28f);
            var shine = Mats.Glossy(Color.white, 1f, 0, 0.6f);
            var eye = Mats.Glossy(Mats.Hex("#1E2440"), 0.9f);
            float s = 0.62f * size;
            Shapes.Make(PrimitiveType.Sphere, root, Vector3.zero, new Vector3(1.25f, 0.82f, 0.62f) * s, body);
            Shapes.Make(PrimitiveType.Cube, root, new Vector3(-0.72f * s, 0, 0), new Vector3(0.42f, 0.42f, 0.12f) * s, body, new Vector3(0, 0, 45));
            Shapes.Make(PrimitiveType.Sphere, root, new Vector3(0, 0.38f * s, 0), new Vector3(0.45f, 0.22f, 0.1f) * s, body);
            Shapes.Make(PrimitiveType.Sphere, root, new Vector3(0.18f * s, 0.2f * s, -0.22f * s), new Vector3(0.32f, 0.14f, 0.1f) * s, shine, new Vector3(0, 0, 20), false);
            Shapes.Make(PrimitiveType.Sphere, root, new Vector3(0.36f * s, 0.06f * s, -0.27f * s), Vector3.one * 0.13f * s, eye, default, false);
            Shapes.Make(PrimitiveType.Sphere, root, new Vector3(0.36f * s, 0.06f * s, 0.27f * s), Vector3.one * 0.13f * s, eye, default, false);
            return root;
        }

        private Transform BuildHole()
        {
            var root = Shapes.Group("IceHole", _root);
            Shapes.Make(PrimitiveType.Cylinder, root, Vector3.zero, new Vector3(LaneWidth * 0.95f, 0.01f, 2.6f), Mats.Glossy(Palette.HoleRim, 0.9f), default, false);
            Shapes.Make(PrimitiveType.Cylinder, root, new Vector3(0, 0.004f, 0), new Vector3(LaneWidth * 0.78f, 0.01f, 2.2f), Mats.Glossy(Palette.HoleWater, 0.98f, 0, 0.1f), default, false);
            // 균열 가장자리 얼음 조각
            var shard = Mats.Glossy(Palette.ArchIce, 0.95f, 0, 0.1f);
            Shapes.Make(PrimitiveType.Cube, root, new Vector3(-0.9f, 0.08f, 0.6f), new Vector3(0.35f, 0.18f, 0.3f), shard, new Vector3(10, 30, 15));
            Shapes.Make(PrimitiveType.Cube, root, new Vector3(0.85f, 0.06f, -0.7f), new Vector3(0.3f, 0.14f, 0.28f), shard, new Vector3(-8, -20, 10));
            return root;
        }

        /// <summary>3레인을 덮는 고드름 아치. 아래쪽 고드름 커튼이 낮게 내려와 있어 슬라이드로만 통과.</summary>
        private Transform BuildArch()
        {
            var root = Shapes.Group("IceArch", _root);
            var ice = Mats.Glossy(Palette.ArchIce, 0.96f, 0.05f, 0.22f);
            var deep = Mats.Glossy(Mats.Hex("#7FD8FF"), 0.96f, 0.05f, 0.18f);
            float half = LaneWidth * 1.9f;
            // 기둥
            Shapes.Make(PrimitiveType.Cylinder, root, new Vector3(-half, 1.6f, 0), new Vector3(0.9f, 1.6f, 0.9f), deep);
            Shapes.Make(PrimitiveType.Cylinder, root, new Vector3(half, 1.6f, 0), new Vector3(0.9f, 1.6f, 0.9f), deep);
            // 반원 아치 (큐브 11개)
            const int seg = 11;
            for (int i = 0; i < seg; i++)
            {
                float a = Mathf.PI * i / (seg - 1);
                var p = new Vector3(Mathf.Cos(a) * half, 3.1f + Mathf.Sin(a) * 1.6f, 0);
                Shapes.Make(PrimitiveType.Cube, root, p, new Vector3(1.1f, 0.55f, 0.9f), ice, new Vector3(0, 0, a * Mathf.Rad2Deg + 90f));
            }
            // 가로 얼음 들보와 고드름 커튼 (아래 끝 높이 ≈ 0.75m)
            Shapes.Make(PrimitiveType.Cube, root, new Vector3(0, 2.2f, 0), new Vector3(half * 2, 0.35f, 0.7f), ice);
            for (int i = 0; i < 13; i++)
            {
                float x = -half + 0.4f + i * (half * 2 - 0.8f) / 12f;
                float len = 1.2f + ((i * 37) % 5) * 0.06f;
                Shapes.Make(PrimitiveType.Capsule, root, new Vector3(x, 2.05f - len * 0.5f - 0.15f, 0), new Vector3(0.22f, len * 0.5f, 0.22f), ice);
            }
            return root;
        }

        /// <summary>가속 빙판: 바닥에서 빛나는 하늘색 판 + 앞을 가리키는 화살표 3개.</summary>
        private Transform BuildBoostPad()
        {
            var root = Shapes.Group("BoostPad", _root);
            var pad = Mats.Glossy(Mats.Hex("#5CF2FF"), 0.95f, 0, 0.9f);
            var arrow = Mats.Glossy(Color.white, 1f, 0, 1.2f);
            Shapes.Make(PrimitiveType.Cube, root, new Vector3(0, 0.005f, 1.5f), new Vector3(LaneWidth * 0.8f, 0.01f, 3.2f), pad, default, false);
            for (int i = 0; i < 3; i++)
            {
                float zz = 0.5f + i * 1.0f;
                Shapes.Make(PrimitiveType.Cube, root, new Vector3(-0.3f, 0.02f, zz), new Vector3(0.75f, 0.01f, 0.18f), arrow, new Vector3(0, 40, 0), false);
                Shapes.Make(PrimitiveType.Cube, root, new Vector3(0.3f, 0.02f, zz), new Vector3(0.75f, 0.01f, 0.18f), arrow, new Vector3(0, -40, 0), false);
            }
            return root;
        }

        /// <summary>말굽 자석: 빨간 U자 + 은색 끝.</summary>
        public static Transform BuildMagnet(Transform parent)
        {
            var root = Shapes.Group("Magnet", parent);
            var red = Mats.Glossy(Mats.Hex("#FF3B5C"), 0.9f, 0.1f, 0.35f);
            var tip = Mats.Glossy(Mats.Hex("#E8F0FF"), 0.95f, 0.8f, 0.2f);
            const int seg = 7;
            for (int i = 0; i < seg; i++)
            {
                float a = Mathf.PI * i / (seg - 1);
                Shapes.Make(PrimitiveType.Cube, root, new Vector3(Mathf.Cos(a) * 0.35f, -Mathf.Sin(a) * 0.35f, 0), new Vector3(0.2f, 0.2f, 0.2f), red, new Vector3(0, 0, a * Mathf.Rad2Deg));
            }
            Shapes.Make(PrimitiveType.Cube, root, new Vector3(-0.35f, 0.2f, 0), new Vector3(0.2f, 0.3f, 0.2f), red);
            Shapes.Make(PrimitiveType.Cube, root, new Vector3(0.35f, 0.2f, 0), new Vector3(0.2f, 0.3f, 0.2f), red);
            Shapes.Make(PrimitiveType.Cube, root, new Vector3(-0.35f, 0.42f, 0), new Vector3(0.2f, 0.14f, 0.2f), tip);
            Shapes.Make(PrimitiveType.Cube, root, new Vector3(0.35f, 0.42f, 0), new Vector3(0.2f, 0.14f, 0.2f), tip);
            return root;
        }

        /// <summary>프로펠러 모자: 줄무늬 캡 + 꼭지 + 날개 2장.</summary>
        public static Transform BuildPropellerHat(Transform parent, out Transform blades)
        {
            var root = Shapes.Group("PropellerHat", parent);
            var capA = Mats.Glossy(Mats.Hex("#FFD23F"), 0.85f, 0, 0.15f);
            var capB = Mats.Glossy(Mats.Hex("#4FE3C1"), 0.85f, 0, 0.15f);
            var blade = Mats.Glossy(Mats.Hex("#FF5FA2"), 0.9f, 0, 0.25f);
            Shapes.Make(PrimitiveType.Sphere, root, Vector3.zero, new Vector3(0.62f, 0.34f, 0.62f), capA);
            Shapes.Make(PrimitiveType.Cylinder, root, new Vector3(0, -0.02f, 0), new Vector3(0.66f, 0.03f, 0.66f), capB);
            Shapes.Make(PrimitiveType.Cylinder, root, new Vector3(0, 0.22f, 0), new Vector3(0.06f, 0.08f, 0.06f), capB);
            blades = Shapes.Group("Blades", root);
            blades.localPosition = new Vector3(0, 0.3f, 0);
            Shapes.Make(PrimitiveType.Cube, blades, Vector3.zero, new Vector3(0.9f, 0.03f, 0.14f), blade);
            Shapes.Make(PrimitiveType.Cube, blades, Vector3.zero, new Vector3(0.14f, 0.03f, 0.9f), blade);
            return root;
        }

        private static float Hash01(long n)
        {
            unchecked
            {
                ulong x = (ulong)n * 0x9E3779B97F4A7C15UL;
                x ^= x >> 29;
                x *= 0xBF58476D1CE4E5B9UL;
                x ^= x >> 32;
                return (x & 0xFFFFFF) / (float)0x1000000;
            }
        }
    }
}
