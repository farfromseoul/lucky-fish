using System.Collections.Generic;
using UnityEngine;

namespace PenguinDash.Art
{
    /// <summary>
    /// 코드로 만드는 재질. 외부 텍스처·모델 없이 색과 광택만으로 "사탕 같은" 룩을 냅니다.
    ///
    /// 빌드에서 셰이더가 빠지지 않도록 에디터 메뉴(Tools > Penguin Dash > 1)가
    /// Resources/PDMaterials 아래에 템플릿 재질 3개를 만들어 두고, 런타임은 그 템플릿을 복제합니다.
    /// 템플릿이 없으면(셋업 전 Play) Shader.Find로 대신 만듭니다.
    /// </summary>
    // 정적 캐시·설정은 앱 수명 동안 유지(도메인 리로드 시 초기화됨)
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Mats
    {
        private static Material _lit, _litEmissive, _sprite;
        private static readonly Dictionary<long, Material> Cache = new Dictionary<long, Material>();
        private static Texture2D _softDot;

        private static Material Template(ref Material slot, string resource, string shaderName, string fallback)
        {
            if (slot != null) return slot;
            slot = Resources.Load<Material>("PDMaterials/" + resource);
            if (slot == null)
            {
                var shader = Shader.Find(shaderName) ?? Shader.Find(fallback);
                slot = new Material(shader);
                if (resource == "PD_LitEmissive") slot.EnableKeyword("_EMISSION");
            }
            return slot;
        }

        private static Material LitTemplate => Template(ref _lit, "PD_Lit", "Universal Render Pipeline/Lit", "Standard");
        private static Material LitEmissiveTemplate => Template(ref _litEmissive, "PD_LitEmissive", "Universal Render Pipeline/Lit", "Standard");
        public static Material SpriteTemplate => Template(ref _sprite, "PD_Sprite", "Sprites/Default", "Unlit/Color");

        /// <summary>광택 있는 불투명 재질. glow > 0이면 같은 색으로 살짝 빛납니다(블룸과 함께 "젤리" 느낌).</summary>
        public static Material Glossy(Color color, float smoothness = 0.8f, float metallic = 0f, float glow = 0f)
        {
            long key = ((long)ColorUtility.ToHtmlStringRGBA(color).GetHashCode() << 20)
                       ^ ((long)(smoothness * 100) << 10) ^ ((long)(metallic * 100) << 3) ^ (long)(glow * 50);
            if (Cache.TryGetValue(key, out var cached)) return cached;

            var m = new Material(glow > 0 ? LitEmissiveTemplate : LitTemplate);
            m.SetColor("_BaseColor", color);
            m.SetColor("_Color", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Glossiness", smoothness);
            m.SetFloat("_Metallic", metallic);
            if (glow > 0)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", color * glow);
            }
            Cache[key] = m;
            return m;
        }

        /// <summary>정점 색·알파를 그대로 쓰는 비조명 재질(하늘, 오로라, 파티클).</summary>
        public static Material VertexColor(int renderQueue = 3000)
        {
            var m = new Material(SpriteTemplate) { renderQueue = renderQueue };
            return m;
        }

        /// <summary>파티클용 부드러운 원 텍스처(코드 생성).</summary>
        public static Texture2D SoftDot
        {
            get
            {
                if (_softDot != null) return _softDot;
                const int n = 64;
                _softDot = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2 - 1, dy = (y + 0.5f) / n * 2 - 1;
                    float a = Mathf.Clamp01(1 - Mathf.Sqrt(dx * dx + dy * dy));
                    a = a * a * (3 - 2 * a);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
                _softDot.SetPixels32(px);
                _softDot.Apply();
                return _softDot;
            }
        }

        public static Material Particle()
        {
            var m = VertexColor();
            m.mainTexture = SoftDot;
            return m;
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }

    /// <summary>기본 도형(구·큐브·캡슐·원기둥)을 조립하는 도우미. 충돌체는 쓰지 않으므로 제거합니다.</summary>
    public static class Shapes
    {
        public static Transform Make(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Material mat,
            Vector3 euler = default, bool shadows = true)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.Destroy(go.GetComponent<Collider>());
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            t.localRotation = Quaternion.Euler(euler);
            t.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = true;
            return t;
        }

        public static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }
    }
}
