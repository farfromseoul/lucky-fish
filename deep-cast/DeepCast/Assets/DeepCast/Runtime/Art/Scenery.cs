using System.Collections.Generic;
using DeepCast.Core;
using UnityEngine;

namespace DeepCast.Art
{
    /// <summary>
    /// 수면 위 풍경 (DC-02): 하늘 돔, 수면, 낚시터별 먼 산·섬·도시 실루엣과 그 "거울 복사본"(수면 아래 뒤집힌 사본 →
    /// 반투명 수면 너머로 반사처럼 보임), 한강 밤의 반포대교 달빛무지개분수, 갈매기 떼(= 어군 힌트).
    /// </summary>
    public sealed class Scenery
    {
        private readonly Transform _root, _cam;
        private readonly Transform _sky;
        private readonly MeshRenderer _water;
        private readonly Material _waterMat;
        private Transform _spotRoot;
        private readonly List<Gull> _gulls = new List<Gull>();
        private readonly Particles _glow;
        private Vector3[] _fountainNozzles = new Vector3[0];
        private float _boilIn;
        private Texture2D _windows;

        public Scenery(Transform parent, Transform cam, Particles glow)
        {
            _root = Meshes.Group("Scenery", parent);
            _cam = cam;
            _glow = glow;
            _sky = Meshes.Spawn("Sky", _root, Meshes.Sphere(950, 32, 64, inward: true), Mats.Sky()).transform;
            _waterMat = Mats.Water();
            _water = Meshes.Spawn("Water", _root, Meshes.RadialWater(), _waterMat);
        }

        public void Build(Spot spot, SkyPalette pal, WaterColumn water)
        {
            if (_spotRoot != null) Object.Destroy(_spotRoot.gameObject);
            _spotRoot = Meshes.Group("Spot_" + spot.Id, _root);
            _gulls.Clear();
            _fountainNozzles = new Vector3[0];

            _waterMat.SetColor("_DeepColor", pal.WaterDeep);
            _waterMat.SetColor("_ShallowColor", pal.WaterScatter);
            _waterMat.SetFloat("_Glitter", pal.Night > 0.5f ? 0.35f : 1f);
            Waves.Scale = spot.Water == Water.Salt ? 1.35f : 0.8f;
            _waterMat.SetFloat("_WaveScale", Waves.Scale);

            Color ridge = pal.Ridge;
            Color ridgeLow = Color.Lerp(pal.Ridge, pal.Fog, 0.35f);
            switch (spot.Id)
            {
                case "hangang":
                    BuildCity(pal);
                    AddRidge(700, -85, 85, 40, 8, 3, ridge * 0.8f, ridge * 0.8f);
                    break;
                case "uiam":
                    AddRidge(620, -70, 75, 110, 30, 11, Color.Lerp(ridge, pal.Fog, 0.5f), ridgeLow);
                    AddRidge(420, -80, 20, 85, 22, 12, Color.Lerp(ridge, pal.Fog, 0.25f), ridgeLow);
                    AddRidge(300, 15, 85, 70, 18, 13, ridge, ridgeLow);
                    break;
                case "yeongheung":
                    AddRidge(820, -40, -8, 22, 6, 21, Color.Lerp(ridge, pal.Fog, 0.55f), ridgeLow);
                    AddRidge(600, 18, 55, 30, 9, 22, Color.Lerp(ridge, pal.Fog, 0.35f), ridgeLow);
                    AddRidge(380, -85, -55, 26, 8, 23, ridge, ridgeLow);
                    AddLighthouse(new Vector3(-200, 0, 330));
                    break;
                default: // 팔당호
                    AddRidge(650, -80, 80, 70, 16, 31, Color.Lerp(ridge, pal.Fog, 0.45f), ridgeLow);
                    AddRidge(380, -85, -15, 45, 12, 32, ridge, ridgeLow);
                    AddRidge(340, 25, 85, 52, 14, 33, ridge, ridgeLow);
                    break;
            }

            // 갈매기 떼: 포인트 위를 빙빙 (한강 밤에는 갈매기 대신 수면 반짝임만)
            if (pal.Night < 0.5f)
            {
                var gullMat = Mats.Prop(Color.Lerp(pal.Ridge, Color.black, 0.4f), 0.3f, default, 0.6f, 0.6f);
                for (int h = 0; h < water.HotspotCount; h++)
                {
                    var hs = water.Hotspots[h];
                    int n = 5 + h;
                    for (int i = 0; i < n; i++) _gulls.Add(new Gull(_spotRoot, gullMat, new Vector3((float)hs.X, 0, (float)hs.Z), i * 1.37f + h * 3.1f));
                }
            }
        }

        private void AddRidge(float dist, float from, float to, float height, float jag, int seed, Color top, Color bottom)
        {
            var mesh = Meshes.Ridge(dist, from, to, height, jag, seed, top, bottom);
            var mat = Mats.Prop(Color.white, 0.15f, default, 0.2f, 0.85f, null, true);
            Meshes.Spawn("Ridge", _spotRoot, mesh, mat);
            // 거울 복사본: y를 뒤집어 수면 아래에 → 반투명 수면 너머로 비친 산
            var mirrorMat = Mats.Prop(new Color(0.75f, 0.72f, 0.78f), 0.15f, default, 0.2f, 0.85f, null, true);
            Meshes.Spawn("RidgeMirror", _spotRoot, mesh, mirrorMat, Vector3.zero, Quaternion.identity, new Vector3(1, -1, 1));
        }

        private void AddLighthouse(Vector3 at)
        {
            var white = Mats.Prop(new Color(0.85f, 0.82f, 0.8f), 1, default, 0.3f, 0.8f);
            Meshes.Prim(PrimitiveType.Cylinder, _spotRoot, at + Vector3.up * 9, new Vector3(3, 9, 3), white);
            Meshes.Prim(PrimitiveType.Sphere, _spotRoot, at + Vector3.up * 19, new Vector3(3.4f, 2.4f, 3.4f), Mats.Prop(new Color(1, 0.9f, 0.6f), 0, new Color(4, 3, 1.5f), 0, 0.6f));
        }

        private Texture2D Windows()
        {
            if (_windows != null) return _windows;
            const int n = 64;
            _windows = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[n * n];
            var rnd = new System.Random(5);
            for (int cy = 0; cy < 8; cy++)
            for (int cx = 0; cx < 8; cx++)
            {
                bool on = rnd.NextDouble() < 0.42;
                float warm = (float)rnd.NextDouble();
                var c = on ? Color.Lerp(new Color(1f, 0.78f, 0.45f), new Color(0.85f, 0.92f, 1f), warm) * (0.6f + 0.4f * (float)rnd.NextDouble()) : Color.black;
                for (int y = 1; y < 6; y++)
                for (int x = 1; x < 6; x++)
                    px[(cy * 8 + y) * n + cx * 8 + x] = c;
            }
            _windows.SetPixels32(px);
            _windows.Apply();
            return _windows;
        }

        /// <summary>한강 반포 야경: 양쪽 빌딩 숲 + 남산타워 비슷한 실루엣 대신 일반 탑 + 반포대교와 무지개분수</summary>
        private void BuildCity(SkyPalette pal)
        {
            var batch = new Meshes.BoxBatch();
            var rnd = new System.Random(17);
            void Row(float dist, float from, float to, float minH, float maxH, float step)
            {
                for (float a = from; a < to; a += step * (0.6f + (float)rnd.NextDouble() * 0.8f))
                {
                    float rad = a * Mathf.Deg2Rad;
                    float d = dist * (0.9f + 0.2f * (float)rnd.NextDouble());
                    float h = Mathf.Lerp(minH, maxH, Mathf.Pow((float)rnd.NextDouble(), 1.6f));
                    float w = 14 + (float)rnd.NextDouble() * 22;
                    var c = new Vector3(Mathf.Sin(rad) * d, h * 0.5f - 1, Mathf.Cos(rad) * d);
                    batch.Add(c, new Vector3(w, h, 14 + (float)rnd.NextDouble() * 10), Quaternion.Euler(0, a, 0), Color.white, 1f / 24f);
                }
            }
            Row(520, -75, 75, 30, 120, 3.2f);
            Row(330, -80, -25, 25, 90, 5f);
            Row(330, 25, 80, 25, 95, 5f);
            var mesh = batch.Build("City");
            var tex = Windows();
            var body = new Color(0.05f, 0.05f, 0.09f);
            Meshes.Spawn("City", _spotRoot, mesh, Mats.Prop(body, 0.3f, new Color(2.2f, 2.0f, 1.8f), 0.2f, 0.55f, tex));
            Meshes.Spawn("CityMirror", _spotRoot, mesh, Mats.Prop(body * 0.6f, 0.3f, new Color(1.2f, 1.1f, 1.0f), 0.2f, 0.55f, tex), Vector3.zero, Quaternion.identity, new Vector3(1, -1, 1));

            // 반포대교: 수면 위 긴 상판 + 교각, 난간 조명, 무지개분수 노즐
            var bridge = new Meshes.BoxBatch();
            float bz = 165;
            bridge.Add(new Vector3(0, 9, bz), new Vector3(900, 2.2f, 8), Quaternion.identity, Color.white);
            for (float x = -420; x <= 420; x += 60) bridge.Add(new Vector3(x, 4, bz), new Vector3(4, 10, 6), Quaternion.identity, Color.white);
            var bmesh = bridge.Build("Bridge");
            var bmat = Mats.Prop(new Color(0.07f, 0.07f, 0.1f), 0.4f, default, 0.3f, 0.5f);
            Meshes.Spawn("Bridge", _spotRoot, bmesh, bmat);
            Meshes.Spawn("BridgeMirror", _spotRoot, bmesh, bmat, Vector3.zero, Quaternion.identity, new Vector3(1, -1, 1));
            var lamp = Mats.Prop(new Color(1, 0.85f, 0.6f), 0, new Color(3, 2.4f, 1.4f), 0, 0.4f);
            var lampMesh = Meshes.PrimitiveMesh(PrimitiveType.Sphere);
            for (float x = -420; x <= 420; x += 18)
            {
                Meshes.Spawn("Lamp", _spotRoot, lampMesh, lamp, new Vector3(x, 10.6f, bz - 4), Quaternion.identity, Vector3.one * 0.9f);
                Meshes.Spawn("LampMirror", _spotRoot, lampMesh, lamp, new Vector3(x, -10.6f, bz - 4), Quaternion.identity, Vector3.one * 0.9f);
            }
            var noz = new List<Vector3>();
            for (float x = -160; x <= 160; x += 8) noz.Add(new Vector3(x, 8.5f, bz - 4.5f));
            _fountainNozzles = noz.ToArray();
        }

        public void Tick(float t, float dt, WaterColumn water)
        {
            _sky.position = _cam.position;
            var cp = _cam.position;
            _water.transform.position = new Vector3(cp.x, 0, cp.z);

            foreach (var g in _gulls) g.Tick(t);

            // 무지개분수: 다리 옆에서 아래로 흩어지는 무지개색 물줄기
            if (_fountainNozzles.Length > 0 && _glow != null)
            {
                for (int k = 0; k < 6; k++)
                {
                    int i = Random.Range(0, _fountainNozzles.Length);
                    float hue = Mathf.Repeat(i / (float)_fountainNozzles.Length * 2 + t * 0.05f, 1);
                    var c = Color.HSVToRGB(hue, 0.75f, 1f) * 1.6f;
                    c.a = 0.55f;
                    _glow.Emit(_fountainNozzles[i], new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-1f, 0.5f), -Random.Range(5f, 8f)), 2.2f, 4.5f, 1.4f, c, 6f, 0.4f);
                }
            }

            // 포인트의 물보라 (어군이 수면을 휘저음)
            _boilIn -= dt;
            if (_boilIn <= 0 && water != null && water.HotspotCount > 0)
            {
                _boilIn = Random.Range(0.25f, 0.7f);
                var hs = water.Hotspots[Random.Range(0, water.HotspotCount)];
                var p = new Vector3((float)hs.X + Random.Range(-2f, 2f), 0.05f, (float)hs.Z + Random.Range(-2f, 2f));
                Ripple(p, 0.4f, 2.4f, 1.6f, 0.55f);
                if (Random.value < 0.6f) Splash(p, 3, 0.8f);
            }
        }

        // ── 효과 도우미 (Fx 파티클로) ──
        public Particles Fx;
        public Particles RippleFx;

        public void Ripple(Vector3 p, float from, float to, float life, float alpha)
        {
            RippleFx?.Emit(new Vector3(p.x, 0.03f, p.z), Vector3.zero, from, to, life, new Color(1, 0.92f, 0.85f, alpha), 0, 0, flat: true);
        }

        public void Splash(Vector3 p, int count, float power)
        {
            if (Fx == null) return;
            for (int i = 0; i < count; i++)
            {
                var v = new Vector3(Random.Range(-1f, 1f), Random.Range(1.5f, 3.2f), Random.Range(-1f, 1f)) * power;
                Fx.Emit(p, v, 0.25f * power + 0.1f, 0.6f * power + 0.2f, Random.Range(0.5f, 0.9f), new Color(1f, 0.93f, 0.88f, 0.75f), 9.8f, 0.5f);
            }
        }

        public void Clear()
        {
            if (_spotRoot != null) Object.Destroy(_spotRoot.gameObject);
            _spotRoot = null;
            _gulls.Clear();
            _fountainNozzles = new Vector3[0];
        }

        private sealed class Gull
        {
            private readonly Transform _t, _wl, _wr;
            private readonly Vector3 _center;
            private readonly float _phase, _radius, _height, _speed;

            public Gull(Transform parent, Material mat, Vector3 center, float phase)
            {
                _t = Meshes.Group("Gull", parent);
                _center = center;
                _phase = phase;
                _radius = 3.5f + (phase * 1.7f) % 4f;
                _height = 6f + (phase * 2.3f) % 5f;
                _speed = 0.45f + (phase * 0.37f) % 0.3f;
                Meshes.Prim(PrimitiveType.Sphere, _t, Vector3.zero, new Vector3(0.14f, 0.12f, 0.42f), mat);
                _wl = Meshes.Group("WL", _t);
                _wr = Meshes.Group("WR", _t);
                Meshes.Prim(PrimitiveType.Cube, _wl, new Vector3(-0.42f, 0, 0), new Vector3(0.84f, 0.02f, 0.2f), mat);
                Meshes.Prim(PrimitiveType.Cube, _wr, new Vector3(0.42f, 0, 0), new Vector3(0.84f, 0.02f, 0.2f), mat);
            }

            public void Tick(float t)
            {
                float a = t * _speed + _phase;
                var p = _center + new Vector3(Mathf.Cos(a) * _radius, _height + Mathf.Sin(t * 0.8f + _phase) * 0.6f, Mathf.Sin(a) * _radius * 0.6f);
                _t.localPosition = p;
                var dir = new Vector3(-Mathf.Sin(a) * _radius, 0, Mathf.Cos(a) * _radius * 0.6f);
                _t.localRotation = Quaternion.LookRotation(dir.normalized) * Quaternion.Euler(0, 0, -15);
                float flap = Mathf.Sin(t * 7 + _phase * 3) * 28 * (0.5f + 0.5f * Mathf.Sin(t * 0.9f + _phase));
                _wl.localRotation = Quaternion.Euler(0, 0, flap + 8);
                _wr.localRotation = Quaternion.Euler(0, 0, -flap - 8);
            }
        }
    }
}
