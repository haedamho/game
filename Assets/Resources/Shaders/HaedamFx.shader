Shader "Haedam/Fx"
{
    // _Kind 0: 낚싯줄·비(색 그대로) 1: 물방울 2: 포인트 빛기둥 3: 마을 워프 물막 4: 연기 5: 불꽃 6: 불똥 7: 공기 방울
    Properties { _Color ("Color", Color) = (1,1,1,1) _Kind ("Kind", Float) = 0 _K ("Strength", Float) = 1 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "HaedamCommon.cginc"
            // 선형 색 공간에서는 겹치는 빛이 더 밝아 보여서 낮춘다
            #ifdef UNITY_COLORSPACE_GAMMA
            #define BEAM_POW 1.0
            #else
            #define BEAM_POW 1.4
            #endif
            float4 _Color; float _Kind, _K;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float f : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o; float3 w = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz; o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.0)); o.uv = v.uv;
                float2 a = v.vertex.xz + 1e-4, b = _WorldSpaceCameraPos.xz - w.xz + 1e-4;
                o.f = _Kind > 1.5 && _Kind < 2.5 ? abs(dot(normalize(a), normalize(b))) : 1.0;
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float t = _HTime; float2 u = i.uv;
                if (_Kind < 0.5) return OutDisplay(_Color.rgb, _Color.a);
                if (_Kind < 1.5)
                {
                    float r = length(u - 0.5) * 2.0, a = 1.0 - smoothstep(0.1, 1.0, r);
                    return OutDisplay(float3(0.95, 0.98, 1.0), a * 0.9);
                }
                if (_Kind < 2.5)
                {
                    float s = 0.86 + 0.09 * sin(u.x * 75.4 + t * 1.3) + 0.05 * sin(u.x * 138.2 - t * 2.1);
                    float a = pow(max(1.0 - u.y, 1e-4), 2.6) * s * _K * smoothstep(0.0, 0.55, i.f);
                    return OutDisplay(float3(1.0, 0.76 + 0.12 * (1.0 - u.y), 0.22 + 0.2 * (1.0 - u.y)), pow(saturate(a), BEAM_POW));
                }
                if (_Kind > 3.5)
                {
                    float2 k = u * 2.0 - 1.0; float d = length(k);
                    if (_Kind < 4.5) return OutDisplay(float3(0.82, 0.80, 0.78), pow(saturate(1.0 - d), 1.5) * _K);
                    if (_Kind < 5.5)
                    {
                        float n = n2(float2(u.x * 3.0 + _K * 7.0, u.y * 2.5 - t * 3.2 + _K * 11.0)), w = (1.0 - u.y) * (0.75 + 0.5 * n) * smoothstep(0.0, 0.12, u.y), a = saturate((w - abs(k.x + (n - 0.5) * u.y * 0.9)) * 3.0);
                        return Out(lerp(float3(3.2, 0.55, 0.04), float3(4.0, 2.3, 0.6), saturate(a * 1.4 - u.y * 0.9)), a * 0.9);
                    }
                    if (_Kind < 6.5) return Out(_Color.rgb * _Color.rgb * 2.6, pow(saturate(1.0 - d), 0.8));
                    float ed = smoothstep(0.62, 0.95, d) * (1.0 - smoothstep(0.95, 1.0, d)); return OutDisplay(float3(0.75, 0.93, 1.0), ed * 0.55 + (1.0 - smoothstep(0.10, 0.22, length(k - float2(-0.35, 0.4)))) * 0.7);
                }
                float2 q = u * 2.0 - 1.0; float r = length(q), an = atan2(q.y, q.x + 1e-5);
                float2 s = float2(cos(an + r * 4.0 - t * 0.9), sin(an + r * 4.0 - t * 0.9)) * r * 3.0;
                float f = n2(s * 1.5 + t * 0.2) * 0.6 + n2(s * 3.7 - t * 0.4) * 0.4;
                float3 c = lerp(float3(0.02, 0.22, 0.38), float3(0.35, 0.92, 1.0), smoothstep(0.35, 0.75, f)); float e2 = smoothstep(0.55, 1.0, r);
                c += float3(0.7, 1.0, 1.0) * e2 * e2 * 0.9 + exp(-r * r * 14.0) * 0.7;
                return Out(c * (0.6 + 0.8 * _K), (1.0 - smoothstep(0.96, 1.0, r)) * (0.35 + 0.55 * _K));
            }
            ENDCG
        }
    }
}
