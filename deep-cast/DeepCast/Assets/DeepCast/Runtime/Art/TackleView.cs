using DeepCast.Core;
using UnityEngine;

namespace DeepCast.Art
{
    /// <summary>
    /// 1인칭 배 앞머리, 낚싯대(LineRenderer, 텐션만큼 휨), 낚싯줄(처짐), 찌(예신·본신에 반응, 밤에는 전자찌).
    /// 위치 단위는 m, 배 = 원점, +z = 앞.
    /// </summary>
    public sealed class TackleView
    {
        public static readonly Vector3 RodBase = new Vector3(0.34f, 1.12f, -0.15f);
        const float RodLength = 3.3f;
        const int RodPts = 14, LinePts = 24;

        private readonly Transform _root;
        private readonly LineRenderer _rod, _line;
        private readonly Transform _float, _floatTip;
        private readonly Material _tipMat;
        private readonly Transform _deck;
        private readonly Vector3[] _rodBuf = new Vector3[RodPts];
        private readonly Vector3[] _lineBuf = new Vector3[LinePts];
        private readonly Transform _reel;

        public Vector3 RodTip { get; private set; }
        public Vector3 FloatPos { get; private set; }
        public bool FloatVisible { get => _float.gameObject.activeSelf; set => _float.gameObject.SetActive(value); }

        private Vector3 _rodDir = new Vector3(0.12f, 0.42f, 1f).normalized;
        private Vector3 _rodDirVel;
        private Vector3 _bend;

        public TackleView(Transform parent, Material lineMat)
        {
            _root = Meshes.Group("Tackle", parent);

            // 배 앞머리 (나무 갑판 + 난간): 화면 아래쪽에 살짝 걸리게
            _deck = Meshes.Group("Deck", _root);
            var wood = Mats.Prop(new Color(0.34f, 0.22f, 0.14f), 1, default, 0.5f, 0);
            var woodDark = Mats.Prop(new Color(0.2f, 0.13f, 0.09f), 1, default, 0.4f, 0);
            var trim = Mats.Prop(new Color(0.75f, 0.72f, 0.66f), 1, default, 0.5f, 0);
            Meshes.Prim(PrimitiveType.Cube, _deck, new Vector3(0, 0.35f, 0.4f), new Vector3(1.9f, 0.06f, 2.2f), wood);
            for (int i = -3; i <= 3; i++) Meshes.Prim(PrimitiveType.Cube, _deck, new Vector3(i * 0.27f, 0.385f, 0.4f), new Vector3(0.012f, 0.01f, 2.2f), woodDark);
            Meshes.Prim(PrimitiveType.Cube, _deck, new Vector3(-0.98f, 0.55f, 0.5f), new Vector3(0.1f, 0.4f, 2.4f), trim, new Vector3(0, 8, 0));
            Meshes.Prim(PrimitiveType.Cube, _deck, new Vector3(0.98f, 0.55f, 0.5f), new Vector3(0.1f, 0.4f, 2.4f), trim, new Vector3(0, -8, 0));
            Meshes.Prim(PrimitiveType.Cube, _deck, new Vector3(0, 0.55f, 1.75f), new Vector3(1.5f, 0.38f, 0.1f), trim);

            // 낚싯대
            _rod = NewLine("Rod", Mats.Prop(new Color(0.06f, 0.06f, 0.07f), 1, default, 1.2f, 0), RodPts);
            _rod.widthCurve = new AnimationCurve(new Keyframe(0, 0.05f), new Keyframe(0.25f, 0.03f), new Keyframe(1, 0.008f));
            _reel = Meshes.Group("Reel", _root);
            Meshes.Prim(PrimitiveType.Cylinder, _reel, Vector3.zero, new Vector3(0.11f, 0.03f, 0.11f), Mats.Prop(new Color(0.75f, 0.6f, 0.3f), 1, default, 1f, 0), new Vector3(0, 0, 90));
            Meshes.Prim(PrimitiveType.Cube, _reel, new Vector3(0, 0.06f, 0), new Vector3(0.02f, 0.08f, 0.02f), Mats.Prop(new Color(0.15f, 0.15f, 0.15f), 1, default, 0.5f, 0));

            // 낚싯줄
            _line = NewLine("Line", lineMat, LinePts);
            _line.widthMultiplier = 0.012f;

            // 찌 (보기 쉽게 실제보다 크게)
            _float = Meshes.Group("Float", _root);
            var red = Mats.Prop(new Color(0.95f, 0.22f, 0.12f), 1, new Color(0.25f, 0.04f, 0.02f), 0.8f, 0.5f);
            var white = Mats.Prop(new Color(0.95f, 0.95f, 0.92f), 1, default, 0.6f, 0.5f);
            var black = Mats.Prop(new Color(0.05f, 0.05f, 0.05f), 1, default, 0.3f, 0.5f);
            Meshes.Prim(PrimitiveType.Sphere, _float, new Vector3(0, 0.05f, 0), new Vector3(0.2f, 0.34f, 0.2f), red);
            Meshes.Prim(PrimitiveType.Cylinder, _float, new Vector3(0, 0.2f, 0), new Vector3(0.12f, 0.02f, 0.12f), white);
            Meshes.Prim(PrimitiveType.Cylinder, _float, new Vector3(0, 0.42f, 0), new Vector3(0.025f, 0.22f, 0.025f), black);
            _tipMat = Mats.Prop(new Color(1f, 0.75f, 0.2f), 0, new Color(3f, 1.8f, 0.4f), 0, 0.3f);
            _floatTip = Meshes.Prim(PrimitiveType.Sphere, _float, new Vector3(0, 0.66f, 0), new Vector3(0.07f, 0.09f, 0.07f), _tipMat);
            _float.localScale = Vector3.one * 1.6f;
        }

        private LineRenderer NewLine(string name, Material mat, int n)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = mat;
            lr.positionCount = n;
            lr.useWorldSpace = true;
            lr.numCapVertices = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.alignment = LineAlignment.View;
            lr.generateLightingData = true;
            return lr;
        }

        /// <summary>밤에는 전자찌 (빨강·초록 발광)</summary>
        public void SetNight(bool night)
        {
            _tipMat.SetColor("_Emission", night ? new Color(6f, 0.6f, 0.3f) : new Color(3f, 1.8f, 0.4f));
            _floatTip.localScale = night ? new Vector3(0.1f, 0.13f, 0.1f) : new Vector3(0.07f, 0.09f, 0.07f);
        }

        /// <param name="aim">낚싯대가 가리킬 방향(세계 좌표 지점)</param>
        /// <param name="raise">0 = 내려놓음, 1 = 높이 듦 (캐스팅 준비·챔질)</param>
        /// <param name="tension">휨 정도 0..1.3</param>
        /// <param name="pullTo">줄이 당기는 지점</param>
        public void TickRod(float dt, Vector3 aim, float raise, float tension, Vector3 pullTo)
        {
            var toAim = aim - RodBase;
            toAim.y = 0;
            var flat = toAim.sqrMagnitude > 0.01f ? toAim.normalized : Vector3.forward;
            var target = (flat * Mathf.Lerp(1f, 0.55f, raise) + Vector3.up * Mathf.Lerp(0.38f, 1.1f, raise)).normalized;
            // 약간 오른쪽으로 들고 있는 자세
            target = (target + Vector3.right * 0.05f).normalized;
            _rodDir = Vector3.SmoothDamp(_rodDir, target, ref _rodDirVel, 0.12f, 20f, dt);
            _rodDir.Normalize();

            var pull = (pullTo - (RodBase + _rodDir * RodLength));
            var side = Vector3.ProjectOnPlane(pull, _rodDir).normalized;
            var bendTarget = side * Mathf.Clamp(tension, 0, 1.3f) * 0.55f;
            _bend = Vector3.Lerp(_bend, bendTarget, 1 - Mathf.Exp(-dt * 12));

            for (int i = 0; i < RodPts; i++)
            {
                float s = (float)i / (RodPts - 1);
                _rodBuf[i] = RodBase + _rodDir * RodLength * s + _bend * RodLength * s * s;
            }
            // 휜 만큼 길이 보정 (끝이 너무 늘어나지 않게)
            RodTip = _rodBuf[RodPts - 1];
            _rod.SetPositions(_rodBuf);
            _reel.position = RodBase + _rodDir * 0.32f + Vector3.down * 0.06f;
            _reel.rotation = Quaternion.LookRotation(_rodDir);
        }

        /// <summary>찌 위치·기울기</summary>
        public void PlaceFloat(Vector3 pos, float tilt, float sinkFraction)
        {
            FloatPos = pos;
            _float.position = pos + Vector3.down * sinkFraction * 0.85f;
            _float.rotation = Quaternion.Euler(tilt * 25f, 0, tilt * 10f);
        }

        /// <summary>줄: 낚싯대 끝 → 끝점. sag = 처짐(m)</summary>
        public void TickLine(Vector3 end, float sag, bool visible = true)
        {
            _line.enabled = visible;
            if (!visible) return;
            var a = RodTip;
            var mid = (a + end) * 0.5f + Vector3.down * sag;
            for (int i = 0; i < LinePts; i++)
            {
                float t = (float)i / (LinePts - 1);
                _lineBuf[i] = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * mid + t * t * end;
            }
            _line.SetPositions(_lineBuf);
        }
    }
}
