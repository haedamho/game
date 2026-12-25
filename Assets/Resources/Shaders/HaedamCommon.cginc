// 공통: 하늘색, 잡음, 색 보정. 규칙 좌표(three.js와 같은 방향)로 계산하므로 월드 z를 뒤집어 넣는다.
#ifndef HAEDAM_COMMON
#define HAEDAM_COMMON
#include "UnityCG.cginc"

float _HTime, _HStorm, _HAmp, _HWake, _HRingO, _HFogK, _HExposure, _HClose;
float3 _HSun, _HDeep, _HLit, _HRip;
float4 _HBoat, _HRing;
float4 _HFish[3];
float4 _HFishO;
float4 _HReef[4];
float4 _HLampP[4];   // 등불 위치(규칙 좌표), w 닿는 거리
float4 _HLampC[4];   // 등불 색과 세기, w 줄어드는 정도
float _HLampOn, _HUnder;

float3 Flip(float3 p) { return float3(p.x, p.y, -p.z); }

float h2(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float n2(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(h2(i), h2(i + float2(1, 0)), f.x), lerp(h2(i + float2(0, 1)), h2(i + float2(1, 1)), f.x), f.y);
}
#ifdef HAEDAM_LOW
#define FB_N 3
#else
#define FB_N 5
#endif
float fb(float2 p)
{
    float s = 0.0, a = 0.5;
    for (int i = 0; i < FB_N; i++) { s += a * n2(p); p = float2(1.6 * p.x - 1.2 * p.y, 1.2 * p.x + 1.6 * p.y); a *= 0.5; }
    return s;
}

float3 skyc(float3 d, float cl)
{
    float y = max(d.y, 0.0);
    float3 c = lerp(float3(0.55, 0.71, 0.85), float3(0.055, 0.21, 0.55), pow(y + 1e-5, 0.40));
    c = lerp(c, float3(0.92, 0.83, 0.70), exp(-y * 13.0) * 0.60);
    float s = max(dot(d, _HSun), 1e-4);
    c += float3(1.0, 0.78, 0.5) * (pow(s, 8.0) * 0.16 + pow(s, 90.0) * 0.35);
    if (cl > 0.5)
    {
        float2 p = d.xz / (y + 0.09);
        float k = fb(p * 0.75 + _HTime * 0.006), k2 = fb(p * 0.75 + _HSun.xz * 0.22 + _HTime * 0.006);
        float m = smoothstep(0.43 - 0.25 * _HStorm, 0.66 - 0.2 * _HStorm, k) * smoothstep(0.0, 0.10, d.y);
        float3 cc = lerp(float3(1.05, 1.02, 0.98), float3(0.56, 0.62, 0.70), saturate((k2 - k) * 2.6 + 0.42));
        c = lerp(c, cc, m * 0.9);
    }
    if (_HStorm > 0.003)
    {
        float3 sc = lerp(float3(0.30, 0.35, 0.39), float3(0.13, 0.16, 0.20), pow(y + 1e-5, 0.45)) * (0.75 + 0.5 * fb(d.xz / (y + 0.12) * 0.9 + _HTime * 0.03));
        c = lerp(c, sc, _HStorm * 0.92);
    }
    return c;
}

// 물속에 어른거리는 빛
float caust(float2 p)
{
    float t = _HTime * 0.5, a = 0.0;
    p += 0.35 * float2(sin(p.y * 1.7 + t), cos(p.x * 1.5 - t));
    a = abs(n2(p * 1.6 + t * 0.35) - n2(p * 1.6 + 7.0 - t * 0.3)); float b = abs(n2(p * 2.9 - t * 0.4) - n2(p * 2.9 + 3.0 + t * 0.35));
    return pow(saturate(1.0 - 2.6 * a), 5.0) * 0.7 + pow(saturate(1.0 - 2.6 * b), 5.0) * 0.45;
}
float3 SRGBToLin(float3 c) { return lerp(c / 12.92, pow(max((c + 0.055) / 1.055, 1e-5), 2.4), step(0.04045, c)); }
float3 LinToSRGB(float3 c) { return lerp(c * 12.92, 1.055 * pow(max(c, 1e-5), 1.0 / 2.4) - 0.055, step(0.0031308, c)); }

// 예시 화면과 같은 ACES 색 보정
float3 Tone(float3 c)
{
    c *= _HExposure / 0.6;
    float3 v = float3(dot(float3(0.59719, 0.35458, 0.04823), c), dot(float3(0.07600, 0.90834, 0.01566), c), dot(float3(0.02840, 0.13383, 0.83777), c));
    float3 a = v * (v + 0.0245786) - 0.000090537, b = v * (0.983729 * v + 0.4329510) + 0.238081;
    v = a / b;
    c = float3(dot(float3(1.60475, -0.53108, -0.07367), v), dot(float3(-0.10208, 1.10813, -0.00605), v), dot(float3(-0.00327, -0.07276, 1.07602), v));
    return saturate(c);
}
// 빛의 양(선형) -> 화면
float4 Out(float3 lin, float a)
{
    lin = Tone(lin);
#ifdef UNITY_COLORSPACE_GAMMA
    lin = LinToSRGB(lin);
#endif
    return float4(lin, a);
}
// 화면에 보일 색을 그대로 -> 화면
float4 OutDisplay(float3 c, float a)
{
#ifndef UNITY_COLORSPACE_GAMMA
    c = SRGBToLin(saturate(c));
#endif
    return float4(c, a);
}
#endif
