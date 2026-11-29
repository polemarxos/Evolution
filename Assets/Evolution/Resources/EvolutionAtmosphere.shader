// A planet's thin blue air seen from orbit: brightest at the rim, lit only on the day side.
Shader "Evolution/Atmosphere"
{
    Properties
    {
        _Color ("Rim colour", Color) = (0.35, 0.6, 1, 1)
        _Power ("Rim power", Float) = 3
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off Cull Back
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color; float _Power;
            float4 _EvoSunDirWS;
            struct v2f { float4 pos : SV_POSITION; float3 n : TEXCOORD0; float3 v : TEXCOORD1; };
            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.v = normalize(_WorldSpaceCameraPos - mul(unity_ObjectToWorld, v.vertex).xyz);
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                float rim = pow(1 - saturate(dot(n, normalize(i.v))), _Power);
                float day = saturate(dot(n, normalize(_EvoSunDirWS.xyz)) * 1.5 + 0.35);
                return fixed4(_Color.rgb * rim * day * 1.6, 1);
            }
            ENDCG
        }
    }
}
