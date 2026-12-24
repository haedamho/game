Shader "Haedam/Model"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Cut ("Alpha cut", Float) = 0
        _Flat ("Flat color", Float) = 0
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
            sampler2D _MainTex; float _Cut, _Flat;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float2 mat : TEXCOORD1; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 wp : TEXCOORD2; float2 mat : TEXCOORD3; float4 col : TEXCOORD4; };
            v2f vert(appdata v)
            {
                v2f o; float3 w = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.0)); o.wp = Flip(w); o.n = Flip(UnityObjectToWorldNormal(v.normal));
                o.uv = v.uv; o.mat = v.mat; o.col = float4(v.color.rgb * v.color.rgb, v.color.a);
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
                if (_Flat > 0.5) return Out(alb * (1.0 - _HStorm * 0.62), 1.0);

                float3 V = normalize(Flip(_WorldSpaceCameraPos) - i.wp), N = normalize(i.n);
                N = dot(N, V) < 0.0 ? -N : N;
                float metal = i.mat.x, ao = pow(max(i.mat.y, 1e-3), 0.6), rough = clamp(i.col.a, 0.08, 1.0), nl = saturate(dot(N, _HSun)), nv = max(dot(N, V), 0.03);
                float3 sunC = float3(1.0, 0.768, 0.509) * 3.1 * (1.0 - _HStorm * 0.88) * smoothstep(0.30, 0.66, ao);
                float dim = 1.0 - 0.35 * _HStorm;
                float3 amb = lerp(float3(0.70, 0.67, 0.62), float3(0.36, 0.48, 0.66), N.y * 0.5 + 0.5) * ao * dim;
                float3 F0 = lerp(0.04, alb, metal), c = alb * (1.0 - metal) * (sunC * nl / 3.14159 + amb);
                // 햇빛 반짝임
                float3 H = normalize(V + _HSun); float a = rough * rough, a2 = a * a, nh = saturate(dot(N, H)), den = nh * nh * (a2 - 1.0) + 1.0;
                float D = a2 / (3.14159 * den * den + 1e-5), k = a * 0.5, vis = 0.25 / ((nl * (1.0 - k) + k) * (nv * (1.0 - k) + k));
                float3 fr = F0 + (1.0 - F0) * pow(1.0 - saturate(dot(V, H)), 5.0);
                c += sunC * nl * min(D * vis, 12.0) * fr;
                // 하늘 비침
                float3 R = reflect(-V, N); float3 env = lerp(skyc(normalize(R), 0.0) * dim, amb, rough * rough);
                float4 r = rough * float4(-1.0, -0.0275, -0.572, 0.022) + float4(1.0, 0.0425, 1.04, -0.04);
                float a004 = min(r.x * r.x, exp2(-9.28 * nv)) * r.x + r.y; float2 ab = float2(-1.04, 1.04) * a004 + r.zw;
                c += env * (F0 * ab.x + ab.y) * ao;
                return Out(c, 1.0);
            }
            ENDCG
        }
    }
}
