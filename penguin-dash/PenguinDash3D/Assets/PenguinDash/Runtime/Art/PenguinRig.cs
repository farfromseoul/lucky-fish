using UnityEngine;

namespace PenguinDash.Art
{
    /// <summary>
    /// 기본 도형으로 조립한 귀여운 펭귄(뒤에서 보는 시점). 빨간 목도리, 주황 부리·발.
    /// 애니메이션은 전부 코드: 뒤뚱 걷기, 좌우 이동 시 몸 기울기, 점프 찌그러짐, 2단 점프 공중제비, 배치기 슬라이드.
    /// </summary>
    public sealed class PenguinRig
    {
        public readonly Transform Root;
        private readonly Transform _pivot;   // 기울기·공중제비
        private readonly Transform _squash;  // 찌그러짐
        private readonly Transform _flipperL, _flipperR, _footL, _footR, _scarfTail;
        private readonly Renderer[] _renderers;
        private readonly Transform _shadow; // 점프 높이·착지 지점을 읽게 해 주는 발밑 그림자
        private readonly Transform _hat, _hatBlades, _magnetBadge;

        private float _squashY = 1f, _squashVel;
        private float _flipAngle; // 2단 점프 공중제비 진행(도)
        private float _slideBlend, _slideVel;
        private float _lean, _leanVel;

        public PenguinRig(Transform parent)
        {
            Root = Shapes.Group("Penguin", parent);
            _pivot = Shapes.Group("Pivot", Root);
            _squash = Shapes.Group("Squash", _pivot);

            var body = Mats.Glossy(Palette.PenguinBody, 0.75f);
            var belly = Mats.Glossy(Palette.PenguinBelly, 0.6f);
            var beak = Mats.Glossy(Palette.Beak, 0.7f);
            var scarf = Mats.Glossy(Palette.Scarf, 0.55f, 0f, 0.15f);
            var cheek = Mats.Glossy(Palette.Cheek, 0.4f);

            const PrimitiveType S = PrimitiveType.Sphere;
            Shapes.Make(S, _squash, new Vector3(0, 0.62f, 0), new Vector3(0.95f, 1.15f, 0.9f), body);
            Shapes.Make(S, _squash, new Vector3(0, 0.55f, 0.2f), new Vector3(0.72f, 0.92f, 0.55f), belly);
            Shapes.Make(S, _squash, new Vector3(0, 1.28f, 0.02f), new Vector3(0.78f, 0.72f, 0.74f), body);
            // 뒤에서도 살짝 보이는 흰 얼굴 테두리와 볼터치
            Shapes.Make(S, _squash, new Vector3(-0.22f, 1.3f, 0.2f), new Vector3(0.32f, 0.34f, 0.3f), belly);
            Shapes.Make(S, _squash, new Vector3(0.22f, 1.3f, 0.2f), new Vector3(0.32f, 0.34f, 0.3f), belly);
            Shapes.Make(S, _squash, new Vector3(-0.3f, 1.18f, 0.22f), new Vector3(0.12f, 0.08f, 0.08f), cheek);
            Shapes.Make(S, _squash, new Vector3(0.3f, 1.18f, 0.22f), new Vector3(0.12f, 0.08f, 0.08f), cheek);
            Shapes.Make(S, _squash, new Vector3(0, 1.22f, 0.4f), new Vector3(0.2f, 0.12f, 0.3f), beak);
            // 목도리 + 꼬리
            Shapes.Make(PrimitiveType.Cylinder, _squash, new Vector3(0, 1.0f, 0), new Vector3(0.84f, 0.06f, 0.8f), scarf);
            _scarfTail = Shapes.Make(PrimitiveType.Cube, _squash, new Vector3(0.18f, 0.86f, -0.4f), new Vector3(0.14f, 0.34f, 0.05f), scarf, new Vector3(10, 0, -12));
            // 날개·발·꼬리
            _flipperL = Shapes.Make(S, _squash, new Vector3(-0.5f, 0.7f, 0), new Vector3(0.16f, 0.52f, 0.32f), body, new Vector3(0, 0, -18));
            _flipperR = Shapes.Make(S, _squash, new Vector3(0.5f, 0.7f, 0), new Vector3(0.16f, 0.52f, 0.32f), body, new Vector3(0, 0, 18));
            _footL = Shapes.Make(S, _squash, new Vector3(-0.2f, 0.05f, 0.12f), new Vector3(0.26f, 0.1f, 0.38f), beak);
            _footR = Shapes.Make(S, _squash, new Vector3(0.2f, 0.05f, 0.12f), new Vector3(0.26f, 0.1f, 0.38f), beak);
            Shapes.Make(S, _squash, new Vector3(0, 0.18f, -0.42f), new Vector3(0.28f, 0.16f, 0.22f), body);

            // 아이템 장착 모습 (기본은 숨김) — 깜빡임 처리 대상에서 빼려고 _renderers 수집 뒤에 만듦
            _renderers = Root.GetComponentsInChildren<Renderer>();
            _hat = TrackView.BuildPropellerHat(_squash, out _hatBlades);
            _hat.localPosition = new Vector3(0, 1.62f, 0);
            _hat.gameObject.SetActive(false);
            _magnetBadge = TrackView.BuildMagnet(Root);
            _magnetBadge.localPosition = new Vector3(0, 2.35f, 0);
            _magnetBadge.localScale = Vector3.one * 0.6f;
            _magnetBadge.gameObject.SetActive(false);

            var shadowMat = Mats.Particle();
            shadowMat.color = new Color(0.05f, 0.1f, 0.3f, 0.45f);
            shadowMat.renderQueue = 3000;
            _shadow = Shapes.Make(PrimitiveType.Quad, parent, Vector3.zero, Vector3.one, shadowMat, new Vector3(90, 0, 0), false);
            _shadow.GetComponent<Renderer>().receiveShadows = false;
        }

        /// <summary>아이템 장착 모습: 프로펠러 모자(비행 중), 머리 위 자석(자석 중).</summary>
        public void TickItems(float time, bool flying, bool magnet)
        {
            if (_hat.gameObject.activeSelf != flying) _hat.gameObject.SetActive(flying);
            if (flying) _hatBlades.localRotation = Quaternion.Euler(0, time * 1500f, 0);
            if (_magnetBadge.gameObject.activeSelf != magnet) _magnetBadge.gameObject.SetActive(magnet);
            if (magnet) _magnetBadge.localRotation = Quaternion.Euler(0, time * 180f, Mathf.Sin(time * 6f) * 10f);
        }

        public void OnJump() { _squashVel = 6f; _squashY = 0.8f; }
        public void OnDoubleJump() { _flipAngle = 360f; _squashVel = 4f; }
        public void OnLand() { _squashY = 0.72f; _squashVel = 0f; }

        /// <param name="lateralVelocity">좌우 속도(레인/초)</param>
        public void Tick(float dt, float time, Vector3 position, float lateralVelocity, bool grounded, bool sliding,
            bool blinkHidden, float speed)
        {
            Root.localPosition = position;
            float s = Mathf.Lerp(1.3f, 0.6f, Mathf.Clamp01(position.y / 1.8f));
            _shadow.localPosition = new Vector3(position.x, 0.02f, 0.05f);
            _shadow.localScale = new Vector3(s, s * 1.2f, 1f);

            // 몸 기울기: 이동 속도에 비례, 스프링으로 부드럽게 (조작감의 핵심 시각 피드백)
            float targetLean = Mathf.Clamp(-lateralVelocity * 6f, -18f, 18f);
            _lean = Mathf.SmoothDamp(_lean, targetLean, ref _leanVel, 0.1f, Mathf.Infinity, dt);

            // 슬라이드: 앞으로 엎드려 배로 미끄러짐
            _slideBlend = Mathf.SmoothDamp(_slideBlend, sliding ? 1f : 0f, ref _slideVel, 0.05f, Mathf.Infinity, dt);

            // 공중제비
            float flipPitch = 0f;
            if (_flipAngle > 0f)
            {
                _flipAngle = Mathf.Max(0f, _flipAngle - dt * 900f);
                flipPitch = 360f - _flipAngle;
            }

            float waddle = grounded && !sliding ? Mathf.Sin(time * speed * 0.75f) * 3.5f : 0f;
            _pivot.localRotation = Quaternion.Euler(flipPitch + _slideBlend * 78f, -lateralVelocity * 2f, _lean + waddle);
            _pivot.localPosition = new Vector3(0, _slideBlend * 0.25f + (flipPitch > 0 ? 0.6f : 0f), _slideBlend * -0.1f);

            // 찌그러짐 스프링 (부피 보존)
            _squashVel += (1f - _squashY) * 260f * dt;
            _squashVel *= Mathf.Exp(-14f * dt);
            _squashY += _squashVel * dt;
            float xz = 1f / Mathf.Sqrt(Mathf.Max(0.3f, _squashY));
            _squash.localScale = new Vector3(xz, _squashY, xz);

            // 날개 파닥임(공중에서 빠르게), 발 번갈아
            float flap = grounded ? Mathf.Sin(time * 10f) * 8f : Mathf.Sin(time * 38f) * 35f;
            _flipperL.localRotation = Quaternion.Euler(0, 0, -18f - flap);
            _flipperR.localRotation = Quaternion.Euler(0, 0, 18f + flap);
            float step = grounded && !sliding ? Mathf.Sin(time * speed * 0.75f) * 0.12f : 0f;
            _footL.localPosition = new Vector3(-0.2f, 0.05f + Mathf.Max(0, step), 0.12f);
            _footR.localPosition = new Vector3(0.2f, 0.05f + Mathf.Max(0, -step), 0.12f);
            _scarfTail.localRotation = Quaternion.Euler(10f + Mathf.Sin(time * 22f) * 18f, 0, -12f + Mathf.Sin(time * 17f) * 10f);

            bool visible = !blinkHidden;
            if (_renderers[0].enabled != visible)
                for (int i = 0; i < _renderers.Length; i++) _renderers[i].enabled = visible;
        }
    }
}
