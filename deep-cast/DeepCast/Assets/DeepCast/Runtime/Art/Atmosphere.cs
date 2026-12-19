using DeepCast.Core;
using UnityEngine;

namespace DeepCast.Art
{
    /// <summary>시간대별 하늘·빛·안개 팔레트. 셰이더 전역 값(_DC*)으로 내보냅니다.</summary>
    public struct SkyPalette
    {
        public Vector3 SunDir;
        public float SunSize;
        public Color Sun, Zenith, Mid, Horizon, Ambient, Fog;
        public float Clouds, Night, FogDensity;
        public Color WaterDeep, WaterScatter;
        public Color Ridge; // 먼 산 실루엣

        public static SkyPalette For(TimeOfDay t)
        {
            if (t == TimeOfDay.Night)
                return new SkyPalette
                {
                    SunDir = new Vector3(0.35f, 0.32f, 1f).normalized, SunSize = 0.0009f, Sun = new Color(0.6f, 0.66f, 0.85f) * 0.6f,
                    Zenith = new Color(0.015f, 0.02f, 0.06f), Mid = new Color(0.06f, 0.06f, 0.15f), Horizon = new Color(0.3f, 0.17f, 0.24f),
                    Ambient = new Color(0.14f, 0.14f, 0.22f), Fog = new Color(0.17f, 0.11f, 0.19f), Clouds = 0.35f, Night = 1, FogDensity = 0.0032f,
                    WaterDeep = new Color(0.008f, 0.012f, 0.025f), WaterScatter = new Color(0.05f, 0.04f, 0.07f), Ridge = new Color(0.04f, 0.035f, 0.07f),
                };
            if (t == TimeOfDay.Day)
                return new SkyPalette
                {
                    SunDir = new Vector3(-0.3f, 0.6f, 1f).normalized, SunSize = 0.0016f, Sun = new Color(1f, 0.95f, 0.85f) * 1.3f,
                    Zenith = new Color(0.18f, 0.36f, 0.7f), Mid = new Color(0.45f, 0.62f, 0.85f), Horizon = new Color(0.8f, 0.86f, 0.92f),
                    Ambient = new Color(0.45f, 0.5f, 0.58f), Fog = new Color(0.75f, 0.82f, 0.9f), Clouds = 0.6f, Night = 0, FogDensity = 0.0022f,
                    WaterDeep = new Color(0.04f, 0.1f, 0.16f), WaterScatter = new Color(0.1f, 0.2f, 0.25f), Ridge = new Color(0.3f, 0.38f, 0.45f),
                };
            // 골든아워 (기본)
            return new SkyPalette
            {
                SunDir = new Vector3(-0.22f, 0.075f, 1f).normalized, SunSize = 0.0022f, Sun = new Color(1f, 0.66f, 0.36f) * 1.7f,
                Zenith = new Color(0.13f, 0.13f, 0.32f), Mid = new Color(0.62f, 0.36f, 0.42f), Horizon = new Color(1f, 0.6f, 0.34f),
                Ambient = new Color(0.4f, 0.28f, 0.32f), Fog = new Color(0.92f, 0.55f, 0.38f), Clouds = 0.85f, Night = 0, FogDensity = 0.0034f,
                WaterDeep = new Color(0.05f, 0.045f, 0.075f), WaterScatter = new Color(0.32f, 0.17f, 0.14f), Ridge = new Color(0.18f, 0.1f, 0.17f),
            };
        }
    }

    public static class Atmosphere
    {
        static readonly int SunDirId = Shader.PropertyToID("_DCSunDir"), SunColorId = Shader.PropertyToID("_DCSunColor"),
            ZenithId = Shader.PropertyToID("_DCZenith"), MidId = Shader.PropertyToID("_DCSkyMid"), HorizonId = Shader.PropertyToID("_DCHorizon"),
            AmbientId = Shader.PropertyToID("_DCAmbient"), FogId = Shader.PropertyToID("_DCFogColor"), ParamsId = Shader.PropertyToID("_DCParams");

        public static SkyPalette Current;

        public static void Apply(SkyPalette p)
        {
            Current = p;
            Shader.SetGlobalVector(SunDirId, new Vector4(p.SunDir.x, p.SunDir.y, p.SunDir.z, p.SunSize));
            Shader.SetGlobalColor(SunColorId, p.Sun);
            Shader.SetGlobalColor(ZenithId, p.Zenith);
            Shader.SetGlobalColor(MidId, p.Mid);
            Shader.SetGlobalColor(HorizonId, p.Horizon);
            Shader.SetGlobalColor(AmbientId, p.Ambient);
            Shader.SetGlobalColor(FogId, p.Fog);
        }

        /// <summary>매 프레임: 시간(물결·구름) 갱신</summary>
        public static void Tick(float time, float fogOverride = -1)
        {
            Shader.SetGlobalVector(ParamsId, new Vector4(time, Current.Night, Current.Clouds, fogOverride >= 0 ? fogOverride : Current.FogDensity));
        }
    }

    /// <summary>수면 높이 — DeepCastWater.shader의 Wave()와 같은 식 (찌·물고기가 물결에 맞춰 뜨도록).</summary>
    public static class Waves
    {
        static readonly Vector4 W0 = new Vector4(0.8f, 0.6f, 9.0f, 0.06f);
        static readonly Vector4 W1 = new Vector4(-0.4f, 0.92f, 5.3f, 0.035f);
        static readonly Vector4 W2 = new Vector4(0.95f, -0.3f, 3.1f, 0.02f);
        public static float Scale = 1f;

        static float Wave(float x, float z, Vector4 w, float t)
        {
            float k = 6.2831853f / w.z;
            float c = Mathf.Sqrt(9.8f / k);
            Vector2 d = new Vector2(w.x, w.y).normalized;
            return w.w * Mathf.Sin(k * (d.x * x + d.y * z - c * t));
        }

        public static float Height(float x, float z, float t) => (Wave(x, z, W0, t) + Wave(x, z, W1, t) + Wave(x, z, W2, t)) * Scale;
    }
}
