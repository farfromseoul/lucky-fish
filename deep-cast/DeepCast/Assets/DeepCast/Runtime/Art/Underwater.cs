using DeepCast.Core;
using UnityEngine;

namespace DeepCast.Art
{
    /// <summary>
    /// DC-06 히트 → 물속 실루엣 컷. 수면 위 무대와 떨어진 곳(y = -400)에 해질녘 톤 물속 무대를 두고,
    /// 컷 동안만 카메라를 옮깁니다. 물고기는 실루엣만 (크기·형태는 실제 어종, 색·무늬는 숨김).
    /// </summary>
    public sealed class Underwater
    {
        public static readonly Vector3 Origin = new Vector3(0, -400, 0);

        private readonly Transform _root;
        private readonly FishModel _fish;
        private readonly LineRenderer _line;
        private readonly Transform[] _shafts = new Transform[6];
        private readonly Material _bgMat;
        private readonly Mesh _bgMesh;
        private readonly Particles _bubbles;
        private float _fishLen;
        private float _t;
        private float _bubbleIn;

        public bool Active => _root.gameObject.activeSelf;

        public Underwater(Transform parent, Transform cam, Material lineMat)
        {
            _root = Meshes.Group("Underwater", parent);
            _root.position = Origin;

            _bgMesh = Meshes.Sphere(70, 24, 32, inward: true);
            _bgMat = Mats.Prop(Color.white, 0, default, 0, 0, null, true);
            Meshes.Spawn("Bg", _root, _bgMesh, _bgMat);

            var add = Mats.Fx(Mats.SoftDot, true, 3100);
            add.SetColor("_Color", new Color(1f, 0.75f, 0.5f, 0.08f));
            var quad = Meshes.Quad(false);
            for (int i = 0; i < _shafts.Length; i++)
            {
                var r = Meshes.Spawn("Shaft", _root, quad, add, new Vector3(-12 + i * 5f, 6, 8 + (i % 2) * 6),
                    Quaternion.Euler(0, 0, -18 + i * 3), new Vector3(2.5f + (i % 3), 34, 1));
                _shafts[i] = r.transform;
            }
            var surf = Meshes.Spawn("Surface", _root, Meshes.Quad(true), Mats.Fx(Mats.SoftDot, true, 3050), new Vector3(0, 14, 10), Quaternion.identity, new Vector3(120, 1, 90));
            surf.sharedMaterial.SetColor("_Color", new Color(1f, 0.62f, 0.35f, 0.9f));

            var rock = Mats.Prop(new Color(0.03f, 0.05f, 0.08f), 0.2f, default, 0.2f, 1);
            var sphere = Meshes.PrimitiveMesh(PrimitiveType.Sphere);
            for (int i = 0; i < 9; i++)
                Meshes.Spawn("Rock", _root, sphere, rock, new Vector3(-24 + i * 6 + (i % 3), -12 - (i % 2) * 2, 6 + (i * 7) % 15), Quaternion.Euler(0, i * 40, 0), new Vector3(8 + i % 4 * 3, 5 + i % 3 * 2, 7));

            _fish = new FishModel(_root, "SilFish");
            _fish.SetSilhouetteColor(new Color(0.015f, 0.025f, 0.045f));

            var lgo = new GameObject("Line");
            lgo.transform.SetParent(_root, false);
            _line = lgo.AddComponent<LineRenderer>();
            _line.sharedMaterial = lineMat;
            _line.positionCount = 2;
            _line.widthMultiplier = 0.02f;
            _line.useWorldSpace = true;

            _bubbles = new Particles("Bubbles", _root, cam, Mats.Fx(Mats.Ring, false, 3200), 96);
            _root.gameObject.SetActive(false);
        }

        private void PaintBackground(SkyPalette pal)
        {
            // 위: 해질녘 주황빛 수중광 → 아래: 짙은 남색 (밤에는 달빛 푸른 톤)
            var top = pal.Night > 0.5f ? new Color(0.25f, 0.32f, 0.5f) : new Color(1f, 0.58f, 0.34f);
            var mid = pal.Night > 0.5f ? new Color(0.04f, 0.08f, 0.16f) : new Color(0.16f, 0.24f, 0.36f);
            var low = new Color(0.01f, 0.03f, 0.06f);
            var v = _bgMesh.vertices;
            var c = new Color[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                float y = v[i].y / 70f;
                c[i] = y > 0 ? Color.Lerp(mid, top, Mathf.Pow(y, 0.7f)) : Color.Lerp(mid, low, Mathf.Pow(-y, 0.6f));
            }
            _bgMesh.colors = c;
        }

        public void Begin(HookedFish fish, SkyPalette pal)
        {
            PaintBackground(pal);
            _root.gameObject.SetActive(true);
            _t = 0;
            _fishLen = (float)fish.LengthCm / 100f;
            _fish.Show(fish.Species, _fishLen, true);
            _fish.SetWiggle(0.12f, 16f);
            _bubbles.Clear();
        }

        public void End()
        {
            _fish.Hide();
            _root.gameObject.SetActive(false);
        }

        /// <summary>카메라 위치를 잡고 물고기를 몸부림치게. 반환: 물고기 화면 기준점(라벨용).</summary>
        public Vector3 Tick(float dt, Camera cam, float time)
        {
            _t += dt;
            // 물고기 크기에 맞춰 카메라 거리 → 화면에서 몸길이 약 60%
            float dist = Mathf.Max(0.8f, _fishLen * 1.9f);
            var fishPos = Origin + new Vector3(Mathf.Sin(_t * 5) * 0.08f * _fishLen, Mathf.Sin(_t * 3.3f) * 0.05f, 6);
            _fish.Root.position = fishPos;
            _fish.Root.rotation = Quaternion.Euler(Mathf.Sin(_t * 7) * 8, 180 + Mathf.Sin(_t * 4.2f) * 22, Mathf.Sin(_t * 9) * 6 - 10);
            var mouth = fishPos + _fish.Root.rotation * (Vector3.right * 0.5f * _fishLen);
            _line.SetPosition(0, mouth + new Vector3(1.5f, 16, 2));
            _line.SetPosition(1, mouth);

            float push = Mathf.SmoothStep(0, 1, Mathf.Clamp01(_t / 2f));
            cam.transform.position = fishPos + new Vector3(0.2f * _fishLen, 0.15f * _fishLen, -dist * Mathf.Lerp(1.25f, 1f, push));
            cam.transform.rotation = Quaternion.LookRotation(fishPos + Vector3.up * 0.05f - cam.transform.position);

            for (int i = 0; i < _shafts.Length; i++)
                _shafts[i].localRotation = Quaternion.Euler(0, 0, -18 + i * 3 + Mathf.Sin(time * 0.6f + i) * 3);

            _bubbleIn -= dt;
            if (_bubbleIn <= 0)
            {
                _bubbleIn = 0.03f;
                var p = mouth + Random.insideUnitSphere * 0.15f * _fishLen;
                _bubbles.Emit(p, new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0.6f, 1.4f), Random.Range(-0.2f, 0.2f)),
                    0.03f + 0.04f * _fishLen, 0.06f + 0.06f * _fishLen, Random.Range(0.8f, 1.5f), new Color(0.9f, 0.95f, 1f, 0.7f), -0.5f, 0.3f);
            }
            _bubbles.Tick(dt);
            return fishPos;
        }
    }
}
