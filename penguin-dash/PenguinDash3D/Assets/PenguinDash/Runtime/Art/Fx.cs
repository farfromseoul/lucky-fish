using UnityEngine;

namespace PenguinDash.Art
{
    /// <summary>파티클: 눈보라, 발밑 눈가루, 수집 반짝이, 충돌 얼음 조각, 2단 점프 별가루.</summary>
    public sealed class Fx
    {
        private readonly ParticleSystem _snow, _spray, _burst;
        private ParticleSystem.EmitParams _ep;

        public Fx(Transform world, Transform camera)
        {
            _snow = Make("Snowfall", camera, 400, ParticleSystemSimulationSpace.World);
            {
                _snow.transform.localPosition = new Vector3(0, 6, 22);
                var main = _snow.main;
                main.startLifetime = 3.5f;
                main.startSpeed = 0;
                main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
                main.startColor = new Color(1, 1, 1, 0.85f);
                var em = _snow.emission; em.enabled = true; em.rateOverTime = 70;
                var shape = _snow.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(26, 1, 40);
                var vel = _snow.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
                vel.y = new ParticleSystem.MinMaxCurve(-2.4f, -1.4f);
                vel.z = new ParticleSystem.MinMaxCurve(-14f, -10f); // 앞으로 달리는 느낌
                _snow.Play();
            }

            _spray = Make("FootSpray", world, 300, ParticleSystemSimulationSpace.World);
            {
                var main = _spray.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
                main.startColor = new Color(0.92f, 0.97f, 1f, 0.9f);
                main.gravityModifier = 0.6f;
                var em = _spray.emission; em.enabled = true; em.rateOverTime = 0;
                var shape = _spray.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 35; shape.radius = 0.2f;
                _spray.transform.localRotation = Quaternion.Euler(-150, 0, 0); // 뒤쪽 위로
                var vel = _spray.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                // 세 축 모두 같은 커브 모드여야 함(Unity 제약)
                vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.z = new ParticleSystem.MinMaxCurve(-8f, -5f);
                var size = _spray.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));
                _spray.Play();
            }

            _burst = Make("Burst", world, 600, ParticleSystemSimulationSpace.World);
            {
                var main = _burst.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 6f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.28f);
                main.gravityModifier = 0.8f;
                var em = _burst.emission; em.enabled = false;
                var shape = _burst.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.25f;
                var size = _burst.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));
                var vel = _burst.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                // 세 축 모두 같은 커브 모드여야 함(Unity 제약)
                vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.z = new ParticleSystem.MinMaxCurve(-12f, -8f); // 세계가 흘러가는 방향으로 같이 밀림
                _burst.Play();
            }
            _ep = new ParticleSystem.EmitParams { applyShapeToPosition = true };
        }

        private static ParticleSystem Make(string name, Transform parent, int max, ParticleSystemSimulationSpace space)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 1f;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = max;
            main.simulationSpace = space;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.material = Mats.Particle();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        /// <summary>발밑 눈가루: 지면에 있을 때 속도에 비례.</summary>
        public void TickSpray(Vector3 feet, bool grounded, bool sliding, float speed)
        {
            _spray.transform.localPosition = feet;
            var em = _spray.emission;
            em.rateOverTime = grounded ? speed * (sliding ? 4.5f : 1.6f) : 0f;
        }

        public void Sparkle(Vector3 pos, Color color, int count = 14)
        {
            _ep.position = pos;
            _ep.startColor = color;
            _burst.Emit(_ep, count);
            _ep.startColor = Color.white;
            _burst.Emit(_ep, count / 2);
        }

        public void IceShatter(Vector3 pos) => Sparkle(pos, Palette.ArchIce, 26);

        public void JumpPuff(Vector3 pos) => Sparkle(pos, new Color(1, 1, 1, 0.9f), 8);
    }
}
