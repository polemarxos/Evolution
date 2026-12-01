// Things that give off their own light and are small: lamp heads, festive bulbs, signal lights. Unlit HDR colour,
// so they always glow (the Standard shader's emission is a keyword variant that may not be in the build).
Shader "Evolution/Glow"
{
    Properties
    {
        _Color ("Light colour (HDR)", Color) = (1, 0.9, 0.7, 1)
        _Intensity ("Intensity", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            fixed4 _Color; float _Intensity;
            struct v2f { float4 pos : SV_POSITION; UNITY_FOG_COORDS(0) };
            v2f vert (appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); UNITY_TRANSFER_FOG(o, o.pos); return o; }
            half4 frag (v2f i) : SV_Target
            {
                half4 c = half4(_Color.rgb * _Intensity, 1);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
}
