Shader "Haedam/Deep"
{
    // 수족관 배경
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+20" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "HaedamCommon.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            // 물체의 위치값은 쓰지 않는다. 웹에서는 셰이더가 바뀌는 순간 앞 물체의 위치가 그대로 남는 일이 있다. 이 공은 늘 원점에 있다
            v2f vert(float4 vertex : POSITION) { v2f o; o.d = Flip(vertex.xyz); o.pos = mul(UNITY_MATRIX_VP, float4(vertex.xyz, 1.0)); return o; }
            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.d); float y = n.y * 0.5 + 0.5;
                float3 c = lerp(float3(0.005, 0.070, 0.125), float3(0.014, 0.165, 0.245), smoothstep(0.30, 0.70, y));
                c = lerp(c, float3(0.10, 0.50, 0.60), smoothstep(0.72, 1.0, y));
                if (n.y > 0.25) c += float3(0.35, 0.75, 0.8) * caust(n.xz / n.y * 1.7) * smoothstep(0.35, 0.9, n.y) * 0.7;
                return Out(c, 1.0);
            }
            ENDCG
        }
    }
}
