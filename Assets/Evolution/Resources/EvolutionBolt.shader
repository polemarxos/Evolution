// A lightning bolt: blinding white-violet light added on top, writing no depth, so the rain fog does not swallow it.
Shader "Evolution/Bolt"
{
    Properties { _Color ("Colour (HDR)", Color) = (2.6, 2.7, 3.2, 1) }
    SubShader
    {
        Tags { "Queue"="Transparent+50" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct v2f { float4 pos : SV_POSITION; };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); return o; }
            half4 frag (v2f i) : SV_Target { return half4(_Color.rgb, 1); }
            ENDCG
        }
    }
}
