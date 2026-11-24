// Lit surface with optional vertex colors and GPU instancing (Built-in Render Pipeline).
Shader "Evolution/Lit"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _UseVertexColor ("Use Vertex Color", Range(0,1)) = 1
        _Glossiness ("Smoothness", Range(0,1)) = 0.08
        _Emission ("Emission", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #pragma multi_compile_instancing
        #pragma target 3.0

        struct Input { float4 color : COLOR; float up; };
        float _InstAmbient;
        fixed4 _EvoAmbSky, _EvoAmbGround;
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.up = UnityObjectToWorldNormal(v.normal).y;
        }
        half _Glossiness;
        half _UseVertexColor;
        fixed4 _Emission;

        UNITY_INSTANCING_BUFFER_START(Props)
            UNITY_DEFINE_INSTANCED_PROP(fixed4, _Color)
        UNITY_INSTANCING_BUFFER_END(Props)

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 vc = lerp(fixed4(1,1,1,1), IN.color, _UseVertexColor);
            fixed4 c = vc * UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
            o.Albedo = c.rgb;
            o.Smoothness = _Glossiness;
            o.Metallic = 0;
            o.Emission = _Emission.rgb + c.rgb * lerp(_EvoAmbGround.rgb, _EvoAmbSky.rgb, saturate(IN.up * 0.5 + 0.5)) * _InstAmbient;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
