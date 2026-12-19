using UnityEngine;

namespace DeepCast.Art
{
    /// <summary>
    /// 가벼운 CPU 파티클: 사각형을 한 메시에 모아 한 번에 그립니다(프레임 중 할당 없음).
    /// Billboard = 카메라를 보는 사각형(물보라·거품·반짝이), Flat = 수면에 눕힌 사각형(물결 고리).
    /// </summary>
    public sealed class Particles
    {
        struct P
        {
            public bool Alive, Flat;
            public Vector3 Pos, Vel;
            public float Age, Life, Size0, Size1, Gravity, Drag;
            public Color Color;
        }

        private readonly P[] _p;
        private readonly Vector3[] _v;
        private readonly Color[] _c;
        private readonly Vector2[] _uv;
        private readonly Mesh _mesh;
        private readonly Transform _cam;
        private int _next;

        public Particles(string name, Transform parent, Transform cam, Material mat, int capacity = 256)
        {
            _cam = cam;
            _p = new P[capacity];
            _v = new Vector3[capacity * 4];
            _c = new Color[capacity * 4];
            _uv = new Vector2[capacity * 4];
            var tris = new int[capacity * 6];
            for (int i = 0; i < capacity; i++)
            {
                _uv[i * 4] = new Vector2(0, 0); _uv[i * 4 + 1] = new Vector2(1, 0); _uv[i * 4 + 2] = new Vector2(1, 1); _uv[i * 4 + 3] = new Vector2(0, 1);
                tris[i * 6] = i * 4; tris[i * 6 + 1] = i * 4 + 2; tris[i * 6 + 2] = i * 4 + 1;
                tris[i * 6 + 3] = i * 4; tris[i * 6 + 4] = i * 4 + 3; tris[i * 6 + 5] = i * 4 + 2;
            }
            _mesh = new Mesh { name = name };
            _mesh.MarkDynamic();
            _mesh.vertices = _v; _mesh.colors = _c; _mesh.uv = _uv; _mesh.triangles = tris;
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2000);
            var r = Meshes.Spawn(name, parent, _mesh, mat);
            r.transform.position = Vector3.zero;
        }

        public void Emit(Vector3 pos, Vector3 vel, float size0, float size1, float life, Color color, float gravity = 0, float drag = 0, bool flat = false)
        {
            ref var p = ref _p[_next];
            _next = (_next + 1) % _p.Length;
            p.Alive = true; p.Flat = flat; p.Pos = pos; p.Vel = vel; p.Age = 0; p.Life = life;
            p.Size0 = size0; p.Size1 = size1; p.Color = color; p.Gravity = gravity; p.Drag = drag;
        }

        public void Clear() { for (int i = 0; i < _p.Length; i++) _p[i].Alive = false; }

        public void Tick(float dt)
        {
            Vector3 right = _cam.right, up = _cam.up;
            for (int i = 0; i < _p.Length; i++)
            {
                ref var p = ref _p[i];
                int b = i * 4;
                if (p.Alive)
                {
                    p.Age += dt;
                    if (p.Age >= p.Life) p.Alive = false;
                }
                if (!p.Alive)
                {
                    _v[b] = _v[b + 1] = _v[b + 2] = _v[b + 3] = Vector3.zero;
                    continue;
                }
                p.Vel.y -= p.Gravity * dt;
                p.Vel *= 1f / (1f + p.Drag * dt);
                p.Pos += p.Vel * dt;
                float t = p.Age / p.Life;
                float s = Mathf.Lerp(p.Size0, p.Size1, t) * 0.5f;
                Color c = p.Color;
                c.a *= t < 0.15f ? t / 0.15f : 1 - (t - 0.15f) / 0.85f;
                Vector3 a, bb;
                if (p.Flat) { a = new Vector3(s, 0, 0); bb = new Vector3(0, 0, s); }
                else { a = right * s; bb = up * s; }
                _v[b] = p.Pos - a - bb; _v[b + 1] = p.Pos + a - bb; _v[b + 2] = p.Pos + a + bb; _v[b + 3] = p.Pos - a + bb;
                _c[b] = _c[b + 1] = _c[b + 2] = _c[b + 3] = c;
            }
            _mesh.vertices = _v;
            _mesh.colors = _c;
        }
    }
}
