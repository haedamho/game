Shader "Haedam/Sea"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ HAEDAM_LOW
            #include "HaedamCommon.cginc"
            #include "HaedamWaves.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 wp : TEXCOORD0; float vh : TEXCOORD1; };

            v2f vert(float4 vertex : POSITION)
            {
                // 물체의 위치값은 쓰지 않는다. 웹에서는 셰이더가 바뀌는 순간 앞 물체의 위치가 그대로 남는 일이 있다. 바다는 늘 카메라를 따라다닌다
                v2f o; float3 w = vertex.xyz + float3(_WorldSpaceCameraPos.x, 0.0, _WorldSpaceCameraPos.z), r = Flip(w), cam = Flip(_WorldSpaceCameraPos);
                float h = 0.0, ds = distance(cam.xz, r.xz); float2 g = 0.0;
                WavesBig(r.xz, ds, h, g);
                w.y += h * _HAmp; o.vh = h; o.wp = Flip(w);
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.0));
                return o;
            }

            float sfish(float2 p, float4 f)
            {
                float2 d = p - f.xy; float c = cos(f.z), s = sin(f.z);
                d = float2(c * d.x + s * d.y, -s * d.x + c * d.y) / f.w; d.y += sin(d.x * 3.0 - _HTime * 6.0) * 0.05;
                float b = length(d * float2(1.0, 3.6)) - 0.5; float2 q = d - float2(-0.60, 0.0);
                float tl = max(abs(q.y) - (0.03 - q.x * 0.75), max(-q.x - 0.17, q.x - 0.14));
                return min(b, tl);
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 wp = i.wp; float vh = i.vh; float2 q = wp.xz, g = 0.0; float t = _HTime, storm = _HStorm;
                float cb = cos(_HBoat.z), sb = sin(_HBoat.z); float2 bd = q - _HBoat.xy, l = float2(cb * bd.x - sb * bd.y, sb * bd.x + cb * bd.y);
                // 배 안쪽으로는 물이 보이지 않게
                float u = (1.974 - l.y) / 4.7;
                if (u > 0.015 && u < 1.0 && abs(l.x) < 0.735 * pow(max(1.0 - pow(u, 2.9), 1e-5), 0.72) - 0.01) discard;

                float3 V = Flip(_WorldSpaceCameraPos) - wp; float ds = length(V); V /= ds; float h = 0.0;
                WavesBig(q, ds, h, g); WavesMid(q, ds, h, g);
                #ifndef HAEDAM_LOW
                WavesFine(q, ds, h, g);
                #endif
                g += (float2(n2(q * 3.1 + t * 0.9), n2(q * 3.1 + 9.0 - t * 0.8)) - 0.5) * 0.20 * exp(-ds * 0.03);
                g += (float2(n2(q * 9.0 + t * 1.6), n2(q * 9.0 + 5.0 - t * 1.5)) - 0.5) * 0.16 * exp(-ds * 0.07);
                #ifndef HAEDAM_LOW
                g += (float2(n2(q * 23.0 + t * 2.6), n2(q * 23.0 + 7.0 - t * 2.3)) - 0.5) * 0.10 * exp(-ds * 0.18);
                #endif
                float2 rd = q - _HRip.xy; float rl = length(rd);
                if (_HRip.z > 0.0 && rl < 9.0) { float w = sin(rl * 7.0 - t * 6.0) * exp(-rl * 0.55) * _HRip.z; g += rd / max(rl, 0.05) * w * 0.5; }
                g *= _HAmp * lerp(1.0, 0.55, smoothstep(20.0, 260.0, ds));

                float3 N = normalize(float3(-g.x, 1.0, -g.y));
                float nv = max(dot(N, V), 0.02), F = 0.02 + 0.98 * pow(1.0 - nv, 5.0); F *= lerp(1.0, 0.72, smoothstep(30.0, 400.0, ds));
                float3 R = reflect(-V, N); R.y = sqrt(R.y * R.y + 0.006);
                float3 refl = skyc(normalize(R), 0.0);
                float3 deep = lerp(_HDeep, float3(0.012, 0.030, 0.040), storm), lit = lerp(_HLit, float3(0.03, 0.075, 0.085), storm);
                float up = saturate(vh * 1.1 + 0.42);
                float3 body = lerp(deep, lit, 0.25 + 0.5 * up * (0.4 + 0.6 * nv));
                float through = saturate(dot(V, -normalize(float3(_HSun.x, 0.0, _HSun.z))) * 0.5 + 0.5);
                body += float3(0.02, 0.17, 0.14) * through * through * through * up * (1.0 - storm);
                float dk = 0.0; [unroll] for (int k = 0; k < 3; k++) dk = max(dk, (1.0 - smoothstep(-0.08, 0.13, sfish(q + g * 0.5, _HFish[k]))) * _HFishO[k]);
                body *= 1.0 - 0.80 * dk; F *= 1.0 - 0.45 * dk;
                float3 c = lerp(body, refl, F);
                float3 H = normalize(V + _HSun); c += float3(1.0, 0.88, 0.68) * pow(max(dot(N, H), 1e-4), 320.0) * 9.0 * (1.0 - 0.7 * _HClose) * (1.0 - storm);

                // 거품: 파도, 뱃길, 뱃전, 암초
                float fo = 0.0, tx = fb(q * 2.6 + float2(t * 0.15, 0.0)), tf = n2(q * 11.0 + t * 0.4);
                fo += smoothstep(0.42, 0.8, vh * _HAmp * 0.9 + tx * 0.42) * lerp(0.22, 1.0, storm) * step(0.0, vh);
                if (abs(l.x) < 14.0 && l.y > -4.0 && l.y < 46.0)
                {
                    float bz = l.y - 1.9, wd = 0.55 + max(bz, 0.0) * 0.15;
                    float core = (1.0 - smoothstep(wd * 0.5, wd, abs(l.x))) * step(0.0, bz) * exp(-max(bz, 0.0) * 0.13);
                    float arm = (1.0 - smoothstep(0.0, 0.30 + max(bz, -1.0) * 0.03, abs(abs(l.x) - (0.75 + max(l.y + 1.4, 0.0) * 0.30)))) * step(-1.5, l.y) * exp(-max(l.y, 0.0) * 0.12);
                    float sk = fb(float2(l.x * 5.0, l.y * 0.9) + q * 0.6);
                    fo += (core * smoothstep(0.22, 0.72, sk) * 1.35 + arm * smoothstep(0.25, 0.7, tx) * 1.25) * _HWake;
                    float hu = length(l * float2(1.0, 0.40)) - 0.98; fo += (1.0 - smoothstep(0.0, 0.22, abs(hu))) * 0.45 * tx * (1.0 + _HWake);
                }
                if (_HRip.z > 0.8 && rl < 3.0)
                    fo += (1.0 - smoothstep(0.10, 0.38 + 0.30 * tx, rl)) * smoothstep(0.2, 0.7, fb(q * 7.0 + t * 0.8)) * 1.5 + (1.0 - smoothstep(0.0, 0.06, abs(rl - 0.80 - 0.08 * sin(t * 3.0)))) * 0.5 * tx;
                [unroll] for (int j = 0; j < 4; j++)
                {
                    float d = length(q - _HReef[j].xy) - _HReef[j].z, s = sin(t * 1.1 + d * 1.6) * 0.25;
                    fo += _HReef[j].w * (1.0 - smoothstep(0.0, 1.15 + s, abs(d - 0.2))) * (0.35 + 1.1 * tx);
                }
                fo = saturate(fo * (0.45 + 0.9 * tx + 0.35 * tf) - 0.12);
                c = lerp(c, lerp(float3(0.86, 0.92, 0.94), float3(0.55, 0.61, 0.65), storm), fo * 0.92);

                // 낚시 포인트의 금빛 고리
                float r = length(q - _HRing.xy), fw = fwidth(r);
                if (_HRingO > 0.003)
                {
                    float d = abs(r - _HRing.z), w = max(0.13, fw * 1.3), pu = 0.86 + 0.14 * sin(t * 3.0), ins = 1.0 - smoothstep(_HRing.z - 0.2, _HRing.z, r);
                    float core = 1.0 - smoothstep(w * 0.6, w * 1.7, d), halo = exp(-d * 1.7) + 0.22 * exp(-d * 0.5);
                    float rp = frac(r / _HRing.z + t * 0.32); rp = smoothstep(0.78, 0.96, rp) * (1.0 - smoothstep(0.96, 1.0, rp)) * ins * smoothstep(0.1, 0.6, r / _HRing.z);
                    c = lerp(c, float3(1.75, 0.92, 0.05), core * _HRingO);
                    c += float3(1.0, 0.47, 0.01) * (halo * 1.05 + ins * 0.07 + rp * 0.42) * pu * _HRingO;
                }
                float3 hz = skyc(normalize(float3(-V.x, 0.012, -V.z)), 0.0);
                c = lerp(c, hz, 1.0 - exp(-pow(ds * max(_HFogK, lerp(0.0021, 0.010, storm)), 1.5)));
                return Out(c, 1.0);
            }
            ENDCG
        }
    }
}
