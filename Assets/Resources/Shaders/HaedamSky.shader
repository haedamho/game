Shader "Haedam/Sky"
{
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
            #pragma multi_compile _ HAEDAM_LOW
            #include "HaedamCommon.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 d : TEXCOORD0; };
            v2f vert(float4 vertex : POSITION)
            {
                v2f o; o.d = Flip(vertex.xyz); o.pos = mul(UNITY_MATRIX_VP, float4(vertex.xyz + _WorldSpaceCameraPos, 1.0)); return o; // 하늘은 늘 카메라가 가운데
            }
            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.d), c = skyc(n, 1.0);
                c += float3(1.0, 0.9, 0.7) * smoothstep(0.9994, 0.9998, dot(n, _HSun)) * 6.0 * (1.0 - _HStorm);
                return Out(c, 1.0);
            }
            ENDCG
        }
    }
}
