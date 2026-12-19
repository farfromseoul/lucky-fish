Shader "DeepCast/Sky"
{
    // 카메라를 따라다니는 안쪽 구에 그리는 해질녘 하늘 (아래 반구 = 거울처럼 비친 하늘)
    SubShader
    {
        Tags { "RenderType"="Background" "Queue"="Background" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off
            Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "DeepCastCommon.hlsl"

            struct A { float4 pos : POSITION; };
            struct V { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            V vert(A i)
            {
                V o;
                float3 w = TransformObjectToWorld(i.pos.xyz);
                o.pos = TransformWorldToHClip(w);
                o.dir = w - _WorldSpaceCameraPos.xyz;
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                return half4(DCSky(normalize(i.dir)), 1);
            }
            ENDHLSL
        }
    }
}
