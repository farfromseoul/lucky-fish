using System.Collections.Generic;
using UnityEngine;

namespace DeepCast.Art
{
    /// <summary>코드로 만드는 메시 모음 (외부 모델 없이 시작, 나중에 모델로 바꾸기 쉽게 렌더 클래스와 분리).</summary>
    public static class Meshes
    {
        /// <summary>카메라 중심 동심원 수면: 가까울수록 촘촘해 물결이 또렷하고, 멀리는 듬성해 정점 수를 아낍니다.</summary>
        public static Mesh RadialWater(float inner = 0.4f, float growth = 1.055f, float maxRadius = 900f, int segments = 96)
        {
            var radii = new List<float> { 0f };
            float r = inner;
            while (r < maxRadius) { radii.Add(r); r = Mathf.Max(r * growth, r + 0.35f); }
            radii.Add(maxRadius);
            int rings = radii.Count;
            var v = new Vector3[rings * segments];
            for (int i = 0; i < rings; i++)
            for (int s = 0; s < segments; s++)
            {
                float a = s * Mathf.PI * 2 / segments;
                v[i * segments + s] = new Vector3(Mathf.Cos(a) * radii[i], 0, Mathf.Sin(a) * radii[i]);
            }
            var tris = new int[(rings - 1) * segments * 6];
            int k = 0;
            for (int i = 0; i < rings - 1; i++)
            for (int s = 0; s < segments; s++)
            {
                int a = i * segments + s, b = i * segments + (s + 1) % segments, c = a + segments, d = b + segments;
                tris[k++] = a; tris[k++] = c; tris[k++] = b;
                tris[k++] = b; tris[k++] = c; tris[k++] = d;
            }
            var m = new Mesh { name = "Water", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = v, triangles = tris };
            m.RecalculateNormals();
            m.bounds = new Bounds(Vector3.zero, new Vector3(maxRadius * 2, 20, maxRadius * 2));
            return m;
        }

        public static Mesh Sphere(float radius, int lat = 24, int lon = 48, bool inward = false)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            for (int y = 0; y <= lat; y++)
            for (int x = 0; x <= lon; x++)
            {
                float th = Mathf.PI * y / lat, ph = Mathf.PI * 2 * x / lon;
                var p = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                v.Add(p * radius);
                n.Add(inward ? -p : p);
                uv.Add(new Vector2((float)x / lon, 1 - (float)y / lat));
            }
            var t = new List<int>();
            for (int y = 0; y < lat; y++)
            for (int x = 0; x < lon; x++)
            {
                int a = y * (lon + 1) + x, b = a + 1, c = a + lon + 1, d = c + 1;
                if (inward) { t.Add(a); t.Add(b); t.Add(c); t.Add(b); t.Add(d); t.Add(c); }
                else { t.Add(a); t.Add(c); t.Add(b); t.Add(b); t.Add(c); t.Add(d); }
            }
            var m = new Mesh { name = "Sphere" };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            return m;
        }

        /// <summary>먼 산·섬 능선 띠. 각도 범위를 따라 높이 노이즈로 윗선을 만들고 아래는 수면 아래까지.</summary>
        public static Mesh Ridge(float distance, float fromDeg, float toDeg, float baseHeight, float jag, int seed, Color top, Color bottom, int steps = 90)
        {
            var v = new List<Vector3>();
            var c = new List<Color>();
            var t = new List<int>();
            var rnd = new System.Random(seed);
            float o1 = (float)rnd.NextDouble() * 100, o2 = (float)rnd.NextDouble() * 100;
            for (int i = 0; i <= steps; i++)
            {
                float u = (float)i / steps;
                float a = Mathf.Deg2Rad * Mathf.Lerp(fromDeg, toDeg, u);
                float d = distance * (1 + 0.15f * (Mathf.PerlinNoise(o1 + u * 3, 0.5f) - 0.5f));
                float h = baseHeight * (0.35f + 0.65f * Mathf.PerlinNoise(o2 + u * 4.5f, 1.7f)) + jag * (Mathf.PerlinNoise(o1 + u * 22, 3.3f) - 0.5f);
                h *= Mathf.SmoothStep(0, 1, Mathf.Min(u, 1 - u) * 6); // 양 끝은 수면으로 낮아짐
                var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                v.Add(dir * d + Vector3.up * Mathf.Max(0.5f, h));
                v.Add(dir * d + Vector3.down * 1.5f);
                c.Add(top); c.Add(bottom);
                if (i > 0)
                {
                    int k = v.Count - 4;
                    t.Add(k); t.Add(k + 2); t.Add(k + 1);
                    t.Add(k + 1); t.Add(k + 2); t.Add(k + 3);
                }
            }
            var m = new Mesh { name = "Ridge" };
            m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0);
            m.RecalculateNormals();
            return m;
        }

        /// <summary>여러 상자를 하나로 합친 메시 (도시 건물, 다리 기둥). uv는 면 크기(m) 기준이라 창문 텍스처가 반복됩니다.</summary>
        public sealed class BoxBatch
        {
            readonly List<Vector3> _v = new List<Vector3>();
            readonly List<Vector3> _n = new List<Vector3>();
            readonly List<Vector2> _uv = new List<Vector2>();
            readonly List<Color> _c = new List<Color>();
            readonly List<int> _t = new List<int>();

            public void Add(Vector3 center, Vector3 size, Quaternion rot, Color color, float uvScale = 0.25f)
            {
                Vector3 h = size * 0.5f;
                Vector3[] dirs = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right, Vector3.up, Vector3.down };
                foreach (var f in dirs)
                {
                    Vector3 u = Mathf.Abs(f.y) > 0.5f ? Vector3.right : Vector3.Cross(Vector3.up, f).normalized;
                    Vector3 w = Vector3.Cross(f, u);
                    float fu = Mathf.Abs(Vector3.Dot(size, u)), fw = Mathf.Abs(Vector3.Dot(size, w));
                    Vector3 fc = Vector3.Scale(f, h);
                    Vector3 hu = u * fu * 0.5f, hw = w * fw * 0.5f;
                    int b = _v.Count;
                    Vector3[] corners = { fc - hu - hw, fc + hu - hw, fc + hu + hw, fc - hu + hw };
                    Vector2[] uvs = { new Vector2(0, 0), new Vector2(fu, 0), new Vector2(fu, fw), new Vector2(0, fw) };
                    for (int i = 0; i < 4; i++)
                    {
                        _v.Add(center + rot * corners[i]);
                        _n.Add(rot * f);
                        _uv.Add(uvs[i] * uvScale);
                        _c.Add(color);
                    }
                    _t.Add(b); _t.Add(b + 2); _t.Add(b + 1);
                    _t.Add(b); _t.Add(b + 3); _t.Add(b + 2);
                }
            }

            public Mesh Build(string name)
            {
                var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                m.SetVertices(_v); m.SetNormals(_n); m.SetUVs(0, _uv); m.SetColors(_c); m.SetTriangles(_t, 0);
                return m;
            }
        }

        public static Mesh Quad(bool horizontal)
        {
            var m = new Mesh { name = horizontal ? "QuadH" : "QuadV" };
            m.vertices = horizontal
                ? new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(0.5f, 0, -0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(-0.5f, 0, 0.5f) }
                : new[] { new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0), new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            m.RecalculateNormals();
            return m;
        }

        /// <summary>렌더러 하나 붙은 GameObject</summary>
        public static MeshRenderer Spawn(string name, Transform parent, Mesh mesh, Material mat, Vector3 pos = default, Quaternion? rot = null, Vector3? scale = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.transform.localScale = scale ?? Vector3.one;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        /// <summary>기본 도형(충돌체 제거)</summary>
        public static Transform Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        private static readonly Dictionary<PrimitiveType, Mesh> PrimCache = new Dictionary<PrimitiveType, Mesh>();

        /// <summary>기본 도형 메시만 (GameObject 없이)</summary>
        public static Mesh PrimitiveMesh(PrimitiveType type)
        {
            if (PrimCache.TryGetValue(type, out var m) && m != null) return m;
            var go = GameObject.CreatePrimitive(type);
            m = go.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(go);
            PrimCache[type] = m;
            return m;
        }

        public static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }
    }
}
