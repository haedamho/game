Shader "Haedam/Model"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Cut ("Alpha cut", Float) = 0
        _Flat ("Flat color", Float) = 0
        _Baked ("Baked sun shade", Float) = 0
        _SunK ("Sun strength", Float) = 1
        _LampK ("Lamp strength", Float) = 1
        _Glow ("Press glow", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "HaedamCommon.cginc"
            sampler2D _MainTex; float _Cut, _Flat, _Baked, _SunK, _LampK, _Glow;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 mat : TEXCOORD1; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 wp : TEXCOORD2; float4 mat : TEXCOORD3; float4 col : TEXCOORD4; float3 lamp : TEXCOORD5; };
            v2f vert(appdata v)
            {
                v2f o; float3 w = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.0)); o.wp = Flip(w); o.n = Flip(UnityObjectToWorldNormal(v.normal));
                o.uv = v.uv; o.mat = v.mat; o.col = float4(v.color.rgb * v.color.rgb, v.color.a); o.lamp = 0.0;
                if (_HLampOn > 0.01)
                {
                    float3 vn = normalize(_WorldSpaceCameraPos - w), n3 = Flip(o.n); if (dot(vn, n3) < 0.0) n3 = -n3;
                    [unroll] for (int i = 0; i < 4; i++)
                    {
                        float3 d = Flip(_HLampP[i].xyz) - w; float l = max(length(d), 0.25), win = saturate(1.0 - pow(l / _HLampP[i].w, 4.0));
                        o.lamp += _HLampC[i].rgb * (saturate(dot(n3, d / l) * 0.85 + 0.15) * win * win / pow(l, _HLampC[i].w));
                    }
                    o.lamp *= _HLampOn * _LampK / 3.14159;
                }
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float4 tx = tex2D(_MainTex, i.uv);
                #ifdef UNITY_COLORSPACE_GAMMA
                tx.rgb = SRGBToLin(tx.rgb);
                #endif
                clip(lerp(1.0, tx.a - 0.35, _Cut));
                float3 alb = tx.rgb * i.col.rgb;
                if (_Flat > 0.5)
                {
                    // 안개 낀 바다에서는 먼 섬이 하늘에 묻힌다
                    float3 fd = i.wp - Flip(_WorldSpaceCameraPos); float3 fl = lerp(alb, skyc(normalize(float3(fd.x, 0.012, fd.z)), 0.0), saturate((_HFogK - 0.0021) * 80.0));
                    return Out(fl * (1.0 - _HStorm * 0.62), 1.0);
                }

                float3 V = normalize(Flip(_WorldSpaceCameraPos) - i.wp), N = normalize(i.n);
                N = dot(N, V) < 0.0 ? -N : N;
                float metal = i.mat.x, ao = pow(max(i.mat.y, 1e-3), 0.6), rough = clamp(i.col.a, 0.08, 1.0), nl = saturate(dot(N, _HSun)), nv = max(dot(N, V), 0.03);
                if (_HUnder > 0.5)
                {
                    float3 ld = normalize(float3(1.5, 8.0, 2.4)); float w2 = saturate(dot(N, ld)) * i.mat.z, ds = length(Flip(_WorldSpaceCameraPos) - i.wp);
                    float3 uc = alb * (float3(0.84, 0.96, 1.0) * (0.72 * w2 + 1.5 * w2 * caust(i.wp.xz * 1.25 + i.wp.y * 0.3)) + lerp(float3(0.10, 0.17, 0.16), float3(0.34, 0.70, 0.82), N.y * 0.5 + 0.5) * ao * 0.62);
                    uc += pow(saturate(dot(N, normalize(V + ld))), 48.0) * (1.0 - rough) * 0.8 * w2;
                    uc = lerp(uc, float3(0.012, 0.115, 0.180), 0.80 * smoothstep(2.6, 10.0, ds));
                    return Out(uc, 1.0);
                }
                float3 sunC = float3(1.0, 0.768, 0.509) * 3.1 * (1.0 - _HStorm * 0.88) * (_Baked > 0.5 ? i.mat.z : smoothstep(0.30, 0.66, ao)) * _SunK;
                float dim = 1.0 - 0.35 * _HStorm;
                float3 amb = lerp(float3(0.70, 0.67, 0.62), float3(0.36, 0.48, 0.66), N.y * 0.5 + 0.5) * ao * dim;
                float3 F0 = lerp(0.04, alb, metal), c = alb * (1.0 - metal * 0.7) * (sunC * nl / 3.14159 + amb * lerp(0.62, 1.0, _SunK) + i.lamp * ao) + alb * (i.mat.w * 2.5 + _Glow);
                // 햇빛 반짝임
                float3 H = normalize(V + _HSun); float a = rough * rough, a2 = a * a, nh = saturate(dot(N, H)), den = nh * nh * (a2 - 1.0) + 1.0;
                float D = a2 / (3.14159 * den * den + 1e-5), k = a * 0.5, vis = 0.25 / ((nl * (1.0 - k) + k) * (nv * (1.0 - k) + k));
                float3 fr = F0 + (1.0 - F0) * pow(1.0 - saturate(dot(V, H)), 5.0);
                c += sunC * nl * min(D * vis, 12.0) * fr;
                // 하늘 비침
                float3 R = reflect(-V, N); float3 env = lerp(skyc(normalize(R), 0.0) * dim, amb, rough * rough);
                float4 r = rough * float4(-1.0, -0.0275, -0.572, 0.022) + float4(1.0, 0.0425, 1.04, -0.04);
                float a004 = min(r.x * r.x, exp2(-9.28 * nv)) * r.x + r.y; float2 ab = float2(-1.04, 1.04) * a004 + r.zw;
                c += env * (F0 * ab.x + ab.y) * ao * lerp(0.35, 1.0, _SunK);
                return Out(c, 1.0);
            }
            ENDCG
        }
    }
}
