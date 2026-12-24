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
        // per person (CreatureView.Faces): the face centre and size, which way it looks, the hands and elbows, and how the
        // face is today: (freckles, age lines, ochre paint, tattoos), (redness from cold, flush, dirty cheeks, sweat),
        // (dust up the legs, -, work-darkened hands, -)
        float4 _EvoHead, _EvoHeadF, _EvoHandR, _EvoHandL, _EvoElbR, _EvoElbL, _EvoFaceA, _EvoFaceB, _EvoFaceC;
        struct Input { float2 uv_MainTex; float3 opos; float hgt; float3 worldPos; };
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
            // a day's dust after work climbs higher, to the thighs
            float dustUp = _EvoFaceC.x * saturate(1.0 - IN.hgt / 0.95) * saturate(n * 1.8 - 0.3) * 0.7;
            dirt = saturate(dirt + dustUp);
            float3 alb = lerp(tex.rgb * (0.96 + fine * 0.08), tex.rgb * float3(0.62, 0.52, 0.42), dirt);
            float gloss = _Glossiness * (0.65 + n * 0.55) * (1.0 - dirt * 0.8);
            if (_EvoHead.w > 0.01)
            {
                float r = _EvoHead.w;
                float3 rel = IN.worldPos - _EvoHead.xyz;
                float3 F = normalize(_EvoHeadF.xyz), U = float3(0, 1, 0), R = normalize(cross(U, F));
                float f = dot(rel, F) / r, u = dot(rel, U) / r, x = dot(rel, R) / r, ax = abs(x);
                float d = length(rel) / r;
                float head = saturate((1.35 - d) * 6.0);
                float front = saturate((f - 0.25) * 4.0) * head;
                float nose = front * saturate((f - 0.7) * 5.0) * saturate(1.0 - ax / 0.22) * saturate(1.0 - abs(u + 0.12) / 0.32);
                float cheek = front * saturate(1.0 - abs(ax - 0.45) / 0.22) * saturate(1.0 - abs(u + 0.25) / 0.28);
                float ear = head * saturate((ax - 0.78) * 6.0) * saturate(1.0 - abs(f) / 0.45) * saturate(1.0 - abs(u + 0.05) / 0.35);
                float brow = front * saturate(1.0 - abs(u - 0.42) / 0.2) * saturate(1.0 - ax / 0.55);
                float crow = head * saturate(1.0 - abs(ax - 0.62) / 0.12) * saturate(1.0 - abs(u - 0.08) / 0.14) * saturate((f + 0.1) * 3.0);
                float chin = front * saturate(1.0 - ax / 0.3) * saturate(1.0 - abs(u + 0.62) / 0.16);
                // warm cheeks, nose and ears (blood near the surface), much redder in the cold and after hard work
                float warm = cheek * (0.35 + _EvoFaceB.x * 0.9 + _EvoFaceB.y * 0.7) + nose * (0.3 + _EvoFaceB.x * 1.2 + _EvoFaceB.y * 0.3) + ear * (0.45 + _EvoFaceB.x * 0.8);
                alb *= lerp(float3(1, 1, 1), float3(1.1, 0.8, 0.78), saturate(warm) * 0.55);
                // freckles across the nose and cheeks (and the shoulders, below the head)
                float sh = saturate(1.0 - abs(u + 2.4) / 0.9) * saturate(f + 0.2) * saturate(d - 1.4);
                float spots = smoothstep(0.74, 0.8, vnoise3(IN.opos * 260.0)) * (front * saturate(1.0 - abs(u + 0.15) / 0.45) + sh * 0.7);
                alb *= 1.0 - spots * _EvoFaceA.x * float3(0.25, 0.33, 0.42);
                // lines of age: across the brow, at the corners of the eyes
                float lines = brow * smoothstep(0.55, 0.95, sin(u * 34.0 + vnoise3(IN.opos * 40.0) * 2.0)) + crow * smoothstep(0.5, 0.95, sin(atan2(u - 0.08, ax - 0.5) * 9.0));
                alb *= 1.0 - lines * _EvoFaceA.y * 0.2;
                gloss *= 1.0 - (brow + crow) * _EvoFaceA.y * 0.4;
                // red ochre at a dance: three bars across each cheek and one down the nose
                float bars = cheek * smoothstep(0.35, 0.5, frac(u * 3.2 + 0.4)) * smoothstep(0.85, 0.7, frac(u * 3.2 + 0.4)) + nose * 0.8;
                alb = lerp(alb, float3(0.55, 0.16, 0.07), saturate(bars * 1.5) * _EvoFaceA.z * 0.85);
                // tattoos: dotted lines on the chin, bands round the arms
                float tat = chin * smoothstep(0.6, 0.85, sin(x * 40.0));
                float er = length(IN.worldPos - _EvoElbR.xyz) / r, el = length(IN.worldPos - _EvoElbL.xyz) / r;
                tat += saturate(1.0 - abs(er - 0.62) / 0.06) + saturate(1.0 - abs(el - 0.62) / 0.06);
                alb = lerp(alb, alb * float3(0.35, 0.4, 0.48), saturate(tat) * _EvoFaceA.w);
                // smudges of earth on a child's cheeks and chin
                float smudge = (cheek + chin) * saturate(vnoise3(IN.opos * 55.0) * 2.2 - 0.9);
                alb = lerp(alb, alb * float3(0.62, 0.52, 0.42), saturate(smudge) * _EvoFaceB.z);
                // hands darkened and roughened by work
                float hr = length(IN.worldPos - _EvoHandR.xyz) / r, hl = length(IN.worldPos - _EvoHandL.xyz) / r;
                float hands = saturate((0.95 - min(hr, hl)) * 4.0);
                alb *= lerp(float3(1, 1, 1), float3(0.78, 0.72, 0.66), hands * _EvoFaceC.z);
                gloss *= 1.0 - hands * _EvoFaceC.z * 0.5;
                // sweat after hard work in the heat: the brow, nose, cheeks and neck shine
                float neck = saturate(1.0 - abs(u + 1.25) / 0.5) * saturate(1.3 - abs(x)) * saturate(f + 0.4) * saturate(d - 1.0) * saturate(2.4 - d);
                gloss = lerp(gloss, 0.78, saturate(brow + nose + cheek * 0.7 + neck * 0.6) * _EvoFaceB.w);
            }
            o.Albedo = alb;
            o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex));
            o.Smoothness = gloss;
            // light that bounces about under the skin: a soft fill from the sky's colour, so a face turned from the sun
            // keeps its shape and colour instead of going to black (most of all dark skin in shade)
            o.Emission = o.Albedo * unity_AmbientSky.rgb * 0.22;
            o.Metallic = 0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
