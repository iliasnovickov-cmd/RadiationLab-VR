Shader "RadiationSandbox/Particle"
{
    Properties
    {
        _Color ("Color", Color) = (0.1, 0.9, 1, 0.8)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Back
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex : SV_POSITION; float glow : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            fixed4 _Color;
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.glow = saturate(1.2 - length(v.vertex.xyz) * 7.0);
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                return fixed4(_Color.rgb * (1.15 + i.glow), _Color.a);
            }
            ENDCG
        }
    }
}
