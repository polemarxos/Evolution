// Skin: the Standard look with what makes skin read as skin rather than plastic. Light bleeds a little past the shadow
// edge in a warm red (scattering under the skin); the sheen varies over the body in fine patches (oilier on the face
// and shoulders, matte elsewhere) instead of one even gloss; in the early ages feet and shins carry dust and earth
// (_EvoDirt, set globally by the era of the people in view).
Shader "Evolution/Skin"
{
    Properties
    {
        _Color ("Colour", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _Glossiness ("Smoothness", Range(0,1)) = 0.32
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        CGPROGRAM
        #pragma surface surf Skin fullforwardshadows vertex:vert
        #pragma target 3.0
        #include "UnityPBSLighting.cginc"
        sampler2D _MainTex, _BumpMap; fixed4 _Color; half _Glossiness; float _EvoDirt;
        struct Input { float2 uv_MainTex; float3 opos; float hgt; };
        float hash3(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
        float vnoise3(float3 x)
        {
            float3 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(hash3(i), hash3(i + float3(1,0,0)), f.x), lerp(hash3(i + float3(0,1,0)), hash3(i + float3(1,1,0)), f.x), f.y),
                        lerp(lerp(hash3(i + float3(0,0,1)), hash3(i + float3(1,0,1)), f.x), lerp(hash3(i + float3(0,1,1)), hash3(i + float3(1,1,1)), f.x), f.y), f.z);
        }
        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float perUnit = length(mul((float3x3)unity_ObjectToWorld, float3(0, 1, 0)));
            o.opos = v.vertex.xyz * perUnit;
            o.hgt = mul(unity_ObjectToWorld, v.vertex).y - unity_ObjectToWorld._m13;    // height above the feet (the body's pivot)
        }
        half4 LightingSkin(SurfaceOutputStandard s, half3 viewDir, UnityGI gi)
        {
            half4 c = LightingStandard(s, viewDir, gi);
            half ndl = dot(s.Normal, gi.light.dir);
            half wrap = saturate((ndl + 0.45) / 1.45) - saturate(ndl);
            c.rgb += s.Albedo * gi.light.color * wrap * half3(0.5, 0.17, 0.09);
            return c;
        }
        void LightingSkin_GI(SurfaceOutputStandard s, UnityGIInput data, inout UnityGI gi) { LightingStandard_GI(s, data, gi); }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 tex = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            float n = vnoise3(IN.opos * 18.0), fine = vnoise3(IN.opos * 70.0);
            // earth on the feet and shins, fading out by the knee, in patches
            float low = saturate(1.0 - IN.hgt / 0.5);
            float dirt = _EvoDirt * low * low * saturate(n * 1.6 - 0.2);
            o.Albedo = lerp(tex.rgb * (0.96 + fine * 0.08), tex.rgb * float3(0.62, 0.52, 0.42), dirt);
            o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex));
            o.Smoothness = _Glossiness * (0.65 + n * 0.55) * (1.0 - dirt * 0.8);
            // light that bounces about under the skin: a soft fill from the sky's colour, so a face turned from the sun
            // keeps its shape and colour instead of going to black (most of all dark skin in shade)
            o.Emission = o.Albedo * unity_AmbientSky.rgb * 0.22;
            o.Metallic = 0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
