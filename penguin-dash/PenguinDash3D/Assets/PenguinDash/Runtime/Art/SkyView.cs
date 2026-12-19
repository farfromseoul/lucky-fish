using UnityEngine;

namespace PenguinDash.Art
{
    /// <summary>
    /// 하늘 그라데이션 + 흔들리는 오로라 띠 + 별 + 먼 빙산. 카메라 x만 따라가 원근 시차가 생깁니다.
    /// 오로라 정점은 미리 잡은 배열을 매 프레임 덮어써 할당이 없습니다.
    /// </summary>
    public sealed class SkyView
    {
        const int AuroraSegments = 56;
        const int AuroraBands = 3;

        private readonly Transform _root;
        private readonly Mesh _skyMesh;
        private readonly Color[] _skyColors = new Color[8];
        private readonly Mesh[] _aurora = new Mesh[AuroraBands];
        private readonly Vector3[][] _auroraVerts = new Vector3[AuroraBands][];
        private readonly Color[][] _auroraColors = new Color[AuroraBands][];
        private readonly ParticleSystem _stars;
        private readonly Material[] _bergMats = new Material[2];
        private ZoneTheme _theme;

        public SkyView(Transform parent)
        {
            _root = Shapes.Group("Sky", parent);

            // 하늘: 카메라 앞 아주 먼 곳의 세로 그라데이션 판 (위 → 중간 → 지평선 → 아래)
            _skyMesh = new Mesh { name = "SkyGradient" };
            float w = 2600f, z = 600f;
            float[] ys = { -200f, 0f, 140f, 900f };
            var v = new Vector3[8];
            for (int i = 0; i < 4; i++)
            {
                v[i * 2] = new Vector3(-w, ys[i], z);
                v[i * 2 + 1] = new Vector3(w, ys[i], z);
            }
            _skyMesh.vertices = v;
            _skyMesh.triangles = new[] { 0, 2, 1, 1, 2, 3, 2, 4, 3, 3, 4, 5, 4, 6, 5, 5, 6, 7 };
            _skyMesh.colors = _skyColors;
            _skyMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 5000);
            MakeMeshObject("SkyGradient", _skyMesh, Mats.VertexColor(998));

            // 오로라 띠
            for (int b = 0; b < AuroraBands; b++)
            {
                _auroraVerts[b] = new Vector3[AuroraSegments * 2];
                _auroraColors[b] = new Color[AuroraSegments * 2];
                var tris = new int[(AuroraSegments - 1) * 6];
                for (int i = 0; i < AuroraSegments - 1; i++)
                {
                    int k = i * 6, a = i * 2;
                    tris[k] = a; tris[k + 1] = a + 2; tris[k + 2] = a + 1;
                    tris[k + 3] = a + 1; tris[k + 4] = a + 2; tris[k + 5] = a + 3;
                }
                var m = new Mesh { name = "Aurora" + b };
                m.MarkDynamic();
                m.vertices = _auroraVerts[b];
                m.colors = _auroraColors[b];
                m.triangles = tris;
                m.bounds = new Bounds(Vector3.zero, Vector3.one * 5000);
                _aurora[b] = m;
                MakeMeshObject("Aurora" + b, m, Mats.VertexColor(1001 + b));
            }

            _stars = MakeStars();

            // 먼 빙산·설산 실루엣 (안개에 섞여 깊이감)
            _bergMats[0] = Mats.Glossy(Mats.Hex("#CFE6FF"), 0.7f);
            _bergMats[1] = Mats.Glossy(Mats.Hex("#E8F3FF"), 0.5f);
            for (int i = 0; i < 14; i++)
            {
                float side = i % 2 == 0 ? -1 : 1;
                float x = side * (28f + (i * 23 % 40));
                float zPos = 120f + (i * 47 % 140);
                float h = 10f + (i * 31 % 22);
                var t = Shapes.Make(PrimitiveType.Cube, _root, new Vector3(x, h * 0.35f, zPos), new Vector3(h * 1.3f, h, h * 0.9f),
                    _bergMats[i % 2], new Vector3(0, i * 37 % 60 - 30, 45), false);
                t.localScale = new Vector3(h, h, h * 0.8f);
            }
        }

        private void MakeMeshObject(string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private ParticleSystem MakeStars()
        {
            var go = new GameObject("Stars");
            go.transform.SetParent(_root, false);
            go.transform.localPosition = new Vector3(0, 260, 560);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = 1e6f;
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 3.2f);
            main.maxParticles = 220;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var em = ps.emission; em.enabled = false;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(1800, 340, 1);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.material = Mats.Particle();
            r.material.renderQueue = 999;
            ps.Emit(220);
            ps.Play();
            return ps;
        }

        public void ApplyTheme(in ZoneTheme theme)
        {
            _theme = theme;
            _skyColors[0] = _skyColors[1] = theme.Fog;
            _skyColors[2] = _skyColors[3] = theme.SkyHorizon;
            _skyColors[4] = _skyColors[5] = theme.SkyMid;
            _skyColors[6] = _skyColors[7] = theme.SkyTop;
            _skyMesh.colors = _skyColors;
            var r = _stars.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial.color = new Color(1, 1, 1, theme.StarStrength);
            _bergMats[0].SetColor("_BaseColor", Color.Lerp(theme.Snow, theme.Ice, 0.6f));
            _bergMats[1].SetColor("_BaseColor", theme.Snow);
        }

        public void Tick(float time, float cameraX)
        {
            _root.localPosition = new Vector3(cameraX * 0.9f, 0, 0);
            float strength = _theme.AuroraStrength;
            for (int b = 0; b < AuroraBands; b++)
            {
                var verts = _auroraVerts[b];
                var cols = _auroraColors[b];
                float baseY = 150f + b * 45f;
                float zPos = 420f + b * 40f;
                float width = 1500f;
                for (int i = 0; i < AuroraSegments; i++)
                {
                    float u = i / (float)(AuroraSegments - 1);
                    float x = (u - 0.5f) * width;
                    float wave = Mathf.Sin(u * 7f + time * (0.25f + b * 0.07f) + b * 1.7f) * 40f
                               + Mathf.Sin(u * 17f - time * 0.4f + b) * 14f;
                    float curtain = 110f + Mathf.Sin(u * 11f + time * 0.6f + b * 2f) * 35f;
                    float y = baseY + wave;
                    verts[i * 2] = new Vector3(x, y, zPos + Mathf.Sin(u * 5f + b) * 60f);
                    verts[i * 2 + 1] = new Vector3(x + wave * 0.3f, y + curtain, zPos + Mathf.Sin(u * 5f + b) * 60f);

                    float edge = Mathf.Sin(u * Mathf.PI); // 양 끝으로 갈수록 사라짐
                    float shimmer = 0.65f + 0.35f * Mathf.Sin(u * 23f + time * 1.3f + b * 3f);
                    Color c = Color.Lerp(_theme.AuroraA, _theme.AuroraB, Mathf.PingPong(u * 1.6f + time * 0.05f + b * 0.3f, 1f));
                    c.a = edge * shimmer * strength * 0.55f;
                    cols[i * 2] = c;
                    c.a = 0f;
                    cols[i * 2 + 1] = c;
                }
                _aurora[b].vertices = verts;
                _aurora[b].colors = cols;
            }
        }
    }
}
