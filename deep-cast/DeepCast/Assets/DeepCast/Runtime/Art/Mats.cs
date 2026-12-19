using System.Collections.Generic;
using UnityEngine;

namespace DeepCast.Art
{
    /// <summary>
    /// 코드로 만드는 재질. 빌드에서 셰이더가 빠지지 않도록 에디터 메뉴(Tools > Deep Cast > 1)가
    /// Resources/DCMaterials 아래에 템플릿 재질을 만들어 두고, 런타임은 그 템플릿을 복제합니다.
    /// 템플릿이 없으면(셋업 전 Play) Shader.Find로 대신 만듭니다.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Mats
    {
        public static readonly string[] TemplateNames = { "DC_Water", "DC_Sky", "DC_Prop", "DC_Fish", "DC_Fx" };
        public static readonly string[] ShaderNames = { "DeepCast/Water", "DeepCast/Sky", "DeepCast/Prop", "DeepCast/Fish", "DeepCast/Fx" };

        private static readonly Material[] Templates = new Material[5];
        private static readonly Dictionary<long, Material> PropCache = new Dictionary<long, Material>();
        private static Texture2D _softDot, _ring, _white;

        private static Material Template(int i)
        {
            if (Templates[i] != null) return Templates[i];
            var m = Resources.Load<Material>("DCMaterials/" + TemplateNames[i]);
            if (m == null)
            {
                var sh = Shader.Find(ShaderNames[i]);
                if (sh == null) { Debug.LogError("[DeepCast] 셰이더를 찾지 못했습니다: " + ShaderNames[i]); sh = Shader.Find("Universal Render Pipeline/Unlit"); }
                m = new Material(sh);
            }
            Templates[i] = m;
            return m;
        }

        public static Material Water() => new Material(Template(0));
        public static Material Sky() => new Material(Template(1));
        public static Material Fish() => new Material(Template(3));

        /// <summary>소품 재질 (같은 값이면 공유).</summary>
        public static Material Prop(Color color, float lit = 1, Color emission = default, float rim = 0.4f, float fog = 1, Texture2D emissionMask = null, bool vertexColor = false)
        {
            long key = ((long)color.GetHashCode() << 24) ^ ((long)emission.GetHashCode() << 8) ^ (long)(lit * 10) ^ ((long)(rim * 10) << 4) ^ ((long)(fog * 10) << 50) ^ (vertexColor ? 1L << 62 : 0);
            if (emissionMask == null && PropCache.TryGetValue(key, out var cached)) return cached;
            var m = new Material(Template(2));
            m.SetColor("_Color", color);
            m.SetColor("_Emission", emission);
            m.SetFloat("_Lit", lit);
            m.SetFloat("_Rim", rim);
            m.SetFloat("_FogMul", fog);
            m.SetFloat("_VColor", vertexColor ? 1 : 0);
            if (emissionMask != null) m.SetTexture("_MainTex", emissionMask);
            else PropCache[key] = m;
            return m;
        }

        /// <summary>효과 재질. additive = 빛(블룸), 아니면 일반 반투명.</summary>
        public static Material Fx(Texture tex, bool additive, int queue = 3000)
        {
            var m = new Material(Template(4)) { renderQueue = queue };
            m.SetTexture("_MainTex", tex);
            m.SetFloat("_SrcBlend", additive ? (float)UnityEngine.Rendering.BlendMode.SrcAlpha : (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", additive ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            return m;
        }

        public static Texture2D White
        {
            get
            {
                if (_white != null) return _white;
                _white = new Texture2D(2, 2);
                _white.SetPixels32(new[] { new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255) });
                _white.Apply();
                return _white;
            }
        }

        /// <summary>부드러운 점 (파티클, 빛 번짐)</summary>
        public static Texture2D SoftDot => _softDot != null ? _softDot : (_softDot = MakeRadial(64, d => { float a = Mathf.Clamp01(1 - d); return a * a * (3 - 2 * a); }));

        /// <summary>얇은 고리 (물결, 조준 링)</summary>
        public static Texture2D Ring => _ring != null ? _ring : (_ring = MakeRadial(128, d => Mathf.Clamp01(1 - Mathf.Abs(d - 0.86f) / 0.1f)));

        public static Texture2D MakeRadial(int n, System.Func<float, float> alpha)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2 - 1, dy = (y + 0.5f) / n * 2 - 1;
                px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(Mathf.Sqrt(dx * dx + dy * dy))) * 255));
            }
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        public static Color Hex(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
    }
}
