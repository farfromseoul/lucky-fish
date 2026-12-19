Shader "DeepCast/Fish"
{
    // 코드로 만든 물고기 몸통. uv.x = 꼬리(0)→머리(1), uv.y = 배(-1)→등(+1).
    // 등·배 색 그라데이션(역그늘), 세로 띠, 반점, 측선, 금속 광택. _Silhouette = 1이면 실루엣만(히트 컷).
    Properties
    {
        _Back ("Back", Color) = (0.2,0.3,0.3,1)
        _Belly ("Belly", Color) = (0.9,0.9,0.85,1)
        _Accent ("Accent", Color) = (0.1,0.1,0.1,1)
        _Pattern ("Stripes(count, strength) Spots(strength, scale)", Vector) = (0,0,0,8)
        _Sheen ("Sheen", Range(0,1)) = 0.5
        _Silhouette ("Silhouette", Range(0,1)) = 0
        _SilColor ("Silhouette Color", Color) = (0.02,0.03,0.05,1)
        _Wiggle ("Wiggle (amp, speed, phase)", Vector) = (0.06, 6, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "DeepCastCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Back, _Belly, _Accent, _SilColor;
            float4 _Pattern;
            float4 _Wiggle;
            float _Sheen;
            float _Silhouette;
            CBUFFER_END

            struct A { float4 pos : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct V { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float2 uv : TEXCOORD2; float4 color : COLOR; };

            V vert(A i)
            {
                V o;
                float3 p = i.pos.xyz;
                // 헤엄: 꼬리 쪽일수록 크게 좌우(z)로 흔든다
                float tail = saturate(1 - i.uv.x);
                float w = sin(_DCParams.x * _Wiggle.y + _Wiggle.z - i.uv.x * 3.0) * _Wiggle.x * tail * tail;
                p.z += w;
                o.world = TransformObjectToWorld(p);
                o.normal = TransformObjectToWorldNormal(i.normal);
                o.pos = TransformWorldToHClip(o.world);
                o.uv = i.uv;
                o.color = i.color;
                return o;
            }

            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.normal) * (front ? 1 : -1);
                float3 v = normalize(_WorldSpaceCameraPos.xyz - i.world);
                float3 sd = normalize(_DCSunDir.xyz);

                float h = i.uv.y; // -1 배 .. +1 등
                float3 col = lerp(_Belly.rgb, _Back.rgb, smoothstep(-0.35, 0.55, h));
                // 세로 띠 (돌돔·쏘가리·블루길 등)
                float stripes = _Pattern.x > 0 ? smoothstep(0.35, 0.6, sin(i.uv.x * _Pattern.x * 6.2831) * 0.5 + 0.5) : 0;
                col = lerp(col, _Accent.rgb, stripes * _Pattern.y * smoothstep(-0.6, 0.2, h));
                // 반점
                float2 sp = float2(i.uv.x * _Pattern.w * 2.2, h * _Pattern.w * 0.6);
                float spots = smoothstep(0.62, 0.72, DCNoise(sp)) * _Pattern.z;
                col = lerp(col, _Accent.rgb, spots * smoothstep(-0.7, 0.0, h));
                // 측선
                col *= 1 - 0.18 * smoothstep(0.05, 0.0, abs(h - 0.12)) * step(0.15, i.uv.x);
                // 지느러미(정점 색 a < 1)는 색을 비치게
                col = lerp(col * i.color.rgb, col, i.color.a);

                float wrap = saturate(dot(n, sd) * 0.55 + 0.45);
                float3 hv = normalize(sd + v);
                float spec = pow(saturate(dot(n, hv)), 40) * _Sheen * 1.6;
                float fres = pow(1 - saturate(dot(n, v)), 4);
                float3 lit = col * (_DCAmbient.rgb * 1.2 + _DCSunColor.rgb * wrap) + _DCSunColor.rgb * spec + fres * _Sheen * 0.35 * _DCSkyMid.rgb;

                float3 sil = _SilColor.rgb + fres * 0.12 * _DCSunColor.rgb;
                return half4(lerp(lit, sil, _Silhouette), 1);
            }
            ENDHLSL
        }
    }
}
