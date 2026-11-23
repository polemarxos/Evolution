// Alpha-cutout leaves, needles, grass and ferns. Two-sided, swaying in the wind, GPU instanced.
Shader "Evolution/Foliage"
{
    Properties
    {
        _MainTex ("Albedo (RGBA)", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Cutoff ("Alpha cutoff", Range(0,1)) = 0.4
        _Wind ("Wind strength", Float) = 1
        _WindHeight ("Wind height scale", Float) = 0.25
        _Translucency ("Light through leaves", Range(0,1)) = 0.35
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
        Cull Off
        LOD 200
        CGPROGRAM
        #pragma surface surf Lambert alphatest:_Cutoff vertex:vert addshadow
        #pragma multi_compile_instancing
        #pragma target 3.0

        sampler2D _MainTex;
        float _Wind, _WindHeight, _Translucency;

        UNITY_INSTANCING_BUFFER_START(Props)
            UNITY_DEFINE_INSTANCED_PROP(fixed4, _Color)
        UNITY_INSTANCING_BUFFER_END(Props)

        struct Input { float2 uv_MainTex; float vface : VFACE; };

        void vert (inout appdata_full v)
        {
            float3 origin = mul(unity_ObjectToWorld, float4(0,0,0,1)).xyz;
            float h = saturate(v.vertex.y * _WindHeight);
            float w = _Wind * h * h * (v.color.r * 0.7 + 0.3);
            float t = _Time.y;
            float gust = 0.6 + 0.4 * sin(t * 0.35 + origin.x * 0.01);
            float3 off;
            off.x = sin(t * 1.3 + origin.x * 0.07 + origin.z * 0.03) + 0.35 * sin(t * 3.7 + v.vertex.x * 3.0 + v.vertex.z * 2.0);
            off.z = cos(t * 1.1 + origin.z * 0.06) * 0.7 + 0.35 * sin(t * 4.1 + v.vertex.y * 3.0);
            off.y = 0;
            v.vertex.xyz += off * w * 0.13 * gust;
        }

        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
            o.Albedo = c.rgb * (IN.vface < 0 ? 0.85 : 1.0);
            o.Alpha = c.a;
            o.Emission = c.rgb * _Translucency * 0.22;
        }
        ENDCG
    }
    FallBack "Legacy Shaders/Transparent/Cutout/VertexLit"
}
