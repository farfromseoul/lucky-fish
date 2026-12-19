#ifndef DEEPCAST_COMMON_INCLUDED
#define DEEPCAST_COMMON_INCLUDED
// Deep Cast 공용: 해질녘 하늘 색 함수, 안개, 노이즈. 전역 값은 Runtime(Atmosphere.cs)이 Shader.SetGlobal*로 넣습니다.
// URP 조명을 쓰지 않고 해 방향·색을 직접 받아서, 빌드 셰이더 스트리핑·조명 설정과 무관하게 같은 그림이 나옵니다.

float4 _DCSunDir;      // xyz = 해 방향(해를 향하는 방향), w = 해 원반 크기
float4 _DCSunColor;
float4 _DCZenith;
float4 _DCSkyMid;
float4 _DCHorizon;
float4 _DCAmbient;
float4 _DCFogColor;
float4 _DCParams;      // x = 시간(초), y = 밤 정도 0..1, z = 구름 양, w = 안개 밀도

float DCHash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }

float DCNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    float a = DCHash(i), b = DCHash(i + float2(1, 0)), c = DCHash(i + float2(0, 1)), d = DCHash(i + float2(1, 1));
    float2 u = f * f * (3 - 2 * f);
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

float DCFbm(float2 p)
{
    float v = 0, a = 0.5;
    [unroll] for (int i = 0; i < 4; i++) { v += a * DCNoise(p); p = p * 2.03 + 17.1; a *= 0.5; }
    return v;
}

// 방향 dir(정규화)의 하늘 색. 아래 반구는 수면 반사처럼 위쪽을 거울로 비춰 어둡게.
float3 DCSky(float3 dir)
{
    bool below = dir.y < 0;
    float3 d = dir;
    d.y = abs(d.y);
    float e = saturate(d.y);
    float3 col = lerp(_DCHorizon.rgb, _DCSkyMid.rgb, saturate(e * 3.2));
    col = lerp(col, _DCZenith.rgb, saturate(pow(e, 0.6) * 1.15 - 0.15));

    float3 sd = normalize(_DCSunDir.xyz);
    float s = saturate(dot(d, sd));
    col += _DCSunColor.rgb * (pow(s, 6) * 0.35 + pow(s, 48) * 0.6);        // 해 주변 번짐
    col += _DCSunColor.rgb * smoothstep(1 - _DCSunDir.w, 1 - _DCSunDir.w * 0.6, s) * 3.0; // 해 원반 (블룸용 HDR)

    // 구름: 수평선 근처에 길게 늘어진 층운
    float2 cp = d.xz / (d.y + 0.12) * 0.9 + float2(_DCParams.x * 0.004, 0);
    float c = DCFbm(cp * float2(0.6, 2.2));
    c = smoothstep(0.55 - _DCParams.z * 0.25, 0.85, c) * saturate(1 - e * 1.6) * _DCParams.z;
    float3 cloudLit = lerp(_DCSkyMid.rgb * 0.75, _DCSunColor.rgb * 1.1, pow(s, 3));
    col = lerp(col, cloudLit, c * 0.8);

    // 별 (밤)
    float2 sp = d.xz / (d.y + 0.3) * 60;
    float star = step(0.9965, DCHash(floor(sp))) * saturate(e * 3) * _DCParams.y;
    col += star * (0.6 + 0.4 * sin(_DCParams.x * 3 + DCHash(floor(sp)) * 40));

    if (below) col *= 0.55;
    return col;
}

float3 DCFog(float3 col, float3 worldPos)
{
    float dist = length(worldPos - _WorldSpaceCameraPos.xyz);
    float f = 1 - exp(-dist * _DCParams.w);
    return lerp(col, _DCFogColor.rgb, saturate(f));
}

#endif
