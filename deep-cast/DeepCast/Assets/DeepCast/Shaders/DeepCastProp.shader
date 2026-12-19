Shader "DeepCast/Prop"
{
    // 배·낚싯대·찌·산·도시 같은 소품. 정점 색 × 색, 해 방향 램버트(감쌈), 테두리광, 발광, 거리 안개.
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Emission ("Emission", Color) = (0,0,0,0)
        _Lit ("Lit", Range(0,1)) = 1
        _Rim ("Rim", Range(0,2)) = 0.4
        _FogMul ("Fog Mul", Range(0,1)) = 1
        _VColor ("Use Vertex Color", Range(0,1)) = 0
        _MainTex ("Emission Mask", 2D) = "white" {}
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "DeepCastCommon.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float4 _Emission;
            float4 _MainTex_ST;
            float _Lit;
            float _Rim;
            float _FogMul;
            float _Cull;
            float _VColor;
            CBUFFER_END

            struct A { float4 pos : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 color : COLOR; float2 uv : TEXCOORD2; };

            V vert(A i)
            {
                V o;
                o.world = TransformObjectToWorld(i.pos.xyz);
                o.normal = TransformObjectToWorldNormal(i.normal);
                o.pos = TransformWorldToHClip(o.world);
                o.color = i.color;
                o.uv = TRANSFORM_TEX(i.uv, _MainTex);
                return o;
            }

            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.normal) * (front ? 1 : -1);
                float3 v = normalize(_WorldSpaceCameraPos.xyz - i.world);
                float3 sd = normalize(_DCSunDir.xyz);
                float3 albedo = _Color.rgb * lerp(float3(1, 1, 1), i.color.rgb, _VColor);
                float wrap = saturate(dot(n, sd) * 0.6 + 0.4);
                float rim = pow(1 - saturate(dot(n, v)), 3) * _Rim * saturate(dot(-v, sd) * 0.5 + 0.6);
                float3 lit = albedo * (_DCAmbient.rgb + _DCSunColor.rgb * wrap * 0.9) + _DCSunColor.rgb * rim;
                float3 col = lerp(albedo, lit, _Lit);
                col += _Emission.rgb * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb;
                float3 fogged = DCFog(col, i.world);
                return half4(lerp(col, fogged, _FogMul), 1);
            }
            ENDHLSL
        }
    }
}
