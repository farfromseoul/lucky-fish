Shader "DeepCast/Water"
{
    // 수면: 정점 물결(사인파 합) + 잔물결 노멀 노이즈 + 프레넬 반사 + 해 반짝임 길.
    // 반투명으로 그려 수면 아래에 둔 "거울 복사본"(산·도시)과 하늘 아래 반구가 비쳐 보이게 합니다.
    // 물속은 보이지 않게, 가까운 곳일수록 불투명한 짙은 물색입니다 (Deep Cast 규칙: 물속은 안 보임).
    Properties
    {
        _DeepColor ("Deep", Color) = (0.05, 0.07, 0.12, 1)
        _ShallowColor ("Scatter", Color) = (0.22, 0.18, 0.2, 1)
        _WaveScale ("Wave Scale", Float) = 1
        _Glitter ("Glitter", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "DeepCastCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _DeepColor;
            float4 _ShallowColor;
            float _WaveScale;
            float _Glitter;
            CBUFFER_END

            // 파도: 방향·파장·진폭·속도 (C# Waves.Height와 같은 식이어야 찌가 물결에 맞춰 뜹니다)
            static const float4 W0 = float4(0.8, 0.6, 9.0, 0.06);
            static const float4 W1 = float4(-0.4, 0.92, 5.3, 0.035);
            static const float4 W2 = float4(0.95, -0.3, 3.1, 0.02);

            float Wave(float2 p, float4 w, float t, out float2 grad)
            {
                float k = 6.2831853 / w.z;
                float c = sqrt(9.8 / k);
                float ph = k * (dot(normalize(w.xy), p) - c * t);
                grad = normalize(w.xy) * k * w.w * cos(ph);
                return w.w * sin(ph);
            }

            struct A { float4 pos : POSITION; };
            struct V { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float2 grad : TEXCOORD1; };

            V vert(A i)
            {
                V o;
                float3 w = TransformObjectToWorld(i.pos.xyz);
                float t = _DCParams.x;
                float2 g0, g1, g2;
                float h = Wave(w.xz, W0, t, g0) + Wave(w.xz, W1, t, g1) + Wave(w.xz, W2, t, g2);
                w.y += h * _WaveScale;
                o.grad = (g0 + g1 + g2) * _WaveScale;
                o.world = w;
                o.pos = TransformWorldToHClip(w);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                float t = _DCParams.x;
                float3 viewV = i.world - _WorldSpaceCameraPos.xyz;
                float dist = length(viewV);
                float3 v = viewV / dist;

                // 잔물결: 노이즈 기울기 두 겹 (멀수록 흐리게 → 반짝임 길이 수평선까지 이어짐)
                float2 p = i.world.xz;
                float e = 0.15;
                float2 q1 = p * 0.9 + float2(t * 0.35, t * 0.2);
                float2 q2 = p * 2.3 - float2(t * 0.5, -t * 0.3);
                float n0 = DCNoise(q1) + 0.5 * DCNoise(q2);
                float nx = DCNoise(q1 + float2(e, 0)) + 0.5 * DCNoise(q2 + float2(e, 0));
                float nz = DCNoise(q1 + float2(0, e)) + 0.5 * DCNoise(q2 + float2(0, e));
                float fade = saturate(1 - dist / 260);
                float2 ripple = float2(nx - n0, nz - n0) / e * 0.22 * (0.35 + 0.65 * fade);
                float3 n = normalize(float3(-(i.grad.x + ripple.x), 1, -(i.grad.y + ripple.y)));

                float cosT = saturate(dot(-v, n));
                float fres = 0.02 + 0.98 * pow(1 - cosT, 5);
                fres = saturate(fres * 1.15);

                float3 r = reflect(v, n);
                r.y = abs(r.y);
                float3 sky = DCSky(r);

                // 해 반짝임 길: 반사 방향과 해 방향이 거의 같을 때 날카로운 하이라이트
                float3 sd = normalize(_DCSunDir.xyz);
                float spec = pow(saturate(dot(r, sd)), 380) * 18 + pow(saturate(dot(r, sd)), 40) * 0.6;
                float sparkle = step(0.82, DCNoise(p * 6 + t * 1.7)) * pow(saturate(dot(r, sd)), 24) * 3;
                float3 glitter = _DCSunColor.rgb * (spec + sparkle) * _Glitter;

                float3 body = lerp(_DeepColor.rgb, _ShallowColor.rgb, saturate(n0 * 0.5)) * (_DCAmbient.rgb * 1.6 + 0.1);
                // 반사는 "뒤에 비치는 것"(하늘 아래 반구·거울 복사본)으로 보이도록 알파를 낮추고, 하늘 색도 조금 더함
                float alpha = saturate(1 - fres * 0.85);
                float3 col = body + sky * fres * 0.45 + glitter;
                col = DCFog(col, i.world);
                alpha = max(alpha, saturate(glitter.r)); // 반짝임은 항상 보이게
                alpha = lerp(alpha, 0.55, saturate((dist - 200) / 400)); // 아주 먼 곳은 하늘 반사 위주
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
