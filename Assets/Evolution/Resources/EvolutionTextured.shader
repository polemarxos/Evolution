// Photo-scanned rocks, logs, bark: albedo + normal map, GPU instanced.
// Uses the same simple lighting path as the foliage shader, which is known to survive Unity's build stripping.
Shader "Evolution/Textured"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Glossiness ("Smoothness", Range(0,1)) = 0.15
        _SpecColor ("Specular colour", Color) = (0.12,0.12,0.12,1)
        _BumpScale ("Normal strength", Float) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        Cull [_Cull]
        CGPROGRAM
        #pragma surface surf BlinnPhong fullforwardshadows addshadow vertex:vert
        #pragma multi_compile_instancing
        #pragma target 3.0
        #include "EvolutionWeather.cginc"
        sampler2D _MainTex, _BumpMap;
        half _Glossiness, _BumpScale;
        float _EvoSnow;
        float _InstAmbient;
        fixed4 _EvoAmbSky, _EvoAmbGround;
        UNITY_INSTANCING_BUFFER_START(Props)
            UNITY_DEFINE_INSTANCED_PROP(fixed4, _Color)
        UNITY_INSTANCING_BUFFER_END(Props)
        struct Input { float2 uv_MainTex; float up; float charred; float facing : VFACE; };
        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.up = UnityObjectToWorldNormal(v.normal).y;
            float sAge; float sc = EvoScorch(mul(unity_ObjectToWorld, v.vertex).xyz, sAge);
            o.charred = sc * saturate(1.0 - sAge * 1.1);
        }
        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
            // charred bark and sooty stones after a wildfire, slowly weathering clean
            c.rgb *= 1.0 - IN.charred * 0.8;
            // wet: darker, shinier
            c.rgb *= 1.0 - _EvoWet * 0.3 * saturate(IN.up + 0.6);
            float snow = _EvoSnow * saturate(IN.up * 2.0 - 0.6);
            o.Albedo = lerp(c.rgb, fixed3(0.66, 0.68, 0.72), snow);      // snow albedo ~0.8: at 0.92 with the sky light on top, flat snowy plates and kerbs glowed under bloom
            o.Emission = o.Albedo * lerp(_EvoAmbGround.rgb, _EvoAmbSky.rgb, saturate(IN.up * (IN.facing < 0 ? -0.5 : 0.5) + 0.5)) * _InstAmbient;
            o.Normal = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale);
            // two-sided tubes (generated trunks) are sometimes wound inside out: light the side we see, not its back
            if (IN.facing < 0) o.Normal.z = -o.Normal.z;
            o.Specular = 0.08 + _Glossiness * 0.6 + _EvoWet * 0.4;
            o.Gloss = (_Glossiness * 0.5 + _EvoWet * 0.4) * (1 - snow * 0.7);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
