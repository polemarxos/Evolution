// Reeds and water lilies: vertex-coloured like Evolution/Lit, swaying with the wind.
// Vertex alpha says how free a vertex is: 0 at a reed's foot, 1 at its tip; lily pads use a little, so they bob.
Shader "Evolution/Reeds"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Glossiness ("Smoothness", Range(0,1)) = 0.1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #pragma target 3.0
        struct Input { float4 color : COLOR; float up; float keep; };
        float _InstAmbient, _EvoWind;
        float4 _EvoWindDir;
        fixed4 _EvoAmbSky, _EvoAmbGround;
        half _Glossiness;
        fixed4 _Color;
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
            float free = v.color.a * v.color.a;
            float t = _Time.y;
            // a steady lean downwind that grows with the wind, gusts rolling across the bed, and a quick flutter
            float gust = 0.5 + 0.5 * sin(t * 1.3 + dot(wp.xz, _EvoWindDir.xz) * 0.35 + sin(t * 0.37 + wp.x * 0.05) * 2.0);
            float lean = (0.05 + _EvoWind * 0.45) * (0.4 + 0.6 * gust);
            float flutter = sin(t * (5.0 + _EvoWind * 6.0) + wp.x * 2.1 + wp.z * 1.7) * (0.015 + _EvoWind * 0.06);
            float3 side = float3(-_EvoWindDir.z, 0, _EvoWindDir.x);
            wp.xz += (_EvoWindDir.xz * lean + side.xz * flutter) * free;
            wp.y -= lean * lean * 0.35 * free;      // bending down as it leans
            wp.y += sin(t * 0.9 + wp.x * 0.7 + wp.z * 0.9) * 0.006 * (1 - v.color.a) * step(0.001, v.color.a);      // pads rock a little on the water
            v.vertex.xyz = mul(unity_WorldToObject, float4(wp, 1)).xyz;
            o.up = UnityObjectToWorldNormal(v.normal).y;
            o.keep = v.texcoord.x;      // 1: keeps its own colour through the seasons (bulrush heads)
        }
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed3 c = IN.color.rgb * lerp(_Color.rgb, fixed3(1, 1, 1), saturate(IN.keep));
            o.Albedo = c;
            o.Smoothness = _Glossiness;
            o.Metallic = 0;
            o.Emission = c * lerp(_EvoAmbGround.rgb, _EvoAmbSky.rgb, saturate(IN.up * 0.5 + 0.5)) * _InstAmbient;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
