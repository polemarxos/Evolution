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
        _Deciduous ("Loses leaves in winter", Float) = 0
        _Grassy ("Grass (dries and browns)", Float) = 0
        _Outdoor ("Takes snow and frost", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" }
        Cull Off
        LOD 200
        CGPROGRAM
        #pragma surface surf Foliage alphatest:_Cutoff vertex:vert addshadow
        #pragma multi_compile_instancing
        #pragma target 3.5

        #include "EvolutionWeather.cginc"
        sampler2D _MainTex;
        float _Wind, _WindHeight, _Translucency, _Deciduous, _Grassy, _Outdoor;
        float _EvoAutumn, _EvoBare, _EvoSnow, _EvoDry, _EvoFrost, _EvoBlossom;
        float _InstAmbient;
        fixed4 _EvoAmbSky, _EvoAmbGround;

        UNITY_INSTANCING_BUFFER_START(Props)
            UNITY_DEFINE_INSTANCED_PROP(fixed4, _Color)
        UNITY_INSTANCING_BUFFER_END(Props)

        struct Input { float2 uv_MainTex; float4 misc; float burnt; float3 worldPos; };   // misc: random, up, base shade, leaves burned; burnt: grass burned

        // Leaves and grass are thin: light reaches both sides and shines through, so no side goes black.
        half4 LightingFoliage (SurfaceOutput s, half3 lightDir, half atten)
        {
            half nl = dot(s.Normal, lightDir);
            half front = saturate(abs(nl) * 0.65 + 0.35);
            half4 c;
            c.rgb = s.Albedo * _LightColor0.rgb * front * atten;
            c.a = s.Alpha;
            return c;
        }

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float3 origin = mul(unity_ObjectToWorld, float4(0,0,0,1)).xyz;
            o.misc.x = frac(sin(dot(origin.xz, float2(12.9898, 78.233))) * 43758.5453);
            o.misc.y = UnityObjectToWorldNormal(v.normal).y;
            // Darker low down where blades and leaves shade each other (vertex red: 0 at the root, 1 at the tip).
            o.misc.z = lerp(1.0, lerp(0.5, 1.0, v.color.r), _Grassy);
            float3 wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
            float sAge; float scorch = EvoScorch(wpos, sAge);
            // Wildfire: leaves and needles are gone for years; grass turns to black stubble, then comes back within months.
            o.misc.w = scorch * saturate(1.0 - sAge * 1.25) * (1.0 - _Grassy);
            o.burnt = scorch * saturate(1.0 - sAge * 6.0) * _Grassy;
            float h = saturate(v.vertex.y * _WindHeight);
            float w = _Wind * h * h * (v.color.r * 0.7 + 0.3);
            float t = _Time.y;
            float gust = 0.6 + 0.4 * sin(t * 0.35 + origin.x * 0.01);
            float3 off;
            off.x = sin(t * 1.3 + origin.x * 0.07 + origin.z * 0.03) + 0.35 * sin(t * 3.7 + v.vertex.x * 3.0 + v.vertex.z * 2.0);
            off.z = cos(t * 1.1 + origin.z * 0.06) * 0.7 + 0.35 * sin(t * 4.1 + v.vertex.y * 3.0);
            off.y = 0;
            float strength = 0.45 + _EvoWind * 1.8;          // calm days barely move, storms whip the plants
            v.vertex.xyz += off * w * 0.13 * gust * strength;
            // steady lean away from the wind, stronger in gusts (world direction, turned into the model's own space)
            float3 lean = float3(_EvoWindDir.x, 0, _EvoWindDir.z) * (_EvoWind * _EvoWind * 0.35 * gust) * w;
            v.vertex.xyz += mul((float3x3)unity_WorldToObject, lean) * length(mul((float3x3)unity_ObjectToWorld, float3(0, 1, 0)));
        }

        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
            // No two plants share exactly the same green: shift brightness and hue a little per plant.
            float r2 = frac(IN.misc.x * 7.31);
            c.rgb *= lerp(0.8, 1.12, IN.misc.x) * IN.misc.z;
            c.rgb *= float3(lerp(1.06, 0.9, r2), 1.0, lerp(0.92, 1.08, frac(IN.misc.x * 3.7)));
            float lum = dot(c.rgb, float3(0.3, 0.59, 0.11));
            // Autumn: each tree turns its own shade of yellow, orange or red.
            float turn = saturate(_EvoAutumn * 1.4 - IN.misc.x * 0.4) * _Deciduous;
            // each tree its own autumn: butter yellow, orange, scarlet, deep wine red or russet brown
            float pick = frac(IN.misc.x * 7.31);
            fixed3 fall = pick < 0.3 ? fixed3(0.95, 0.78, 0.18) : pick < 0.55 ? fixed3(0.95, 0.5, 0.1) : pick < 0.75 ? fixed3(0.88, 0.2, 0.07) : pick < 0.88 ? fixed3(0.6, 0.12, 0.14) : fixed3(0.62, 0.4, 0.18);
            fall = lerp(fall, fall.gbr * 0.3 + fall * 0.8, 0.12) * lum * 2.2;
            c.rgb = lerp(c.rgb, fall, turn);
            // Spring: about one broadleaf tree in four flowers (blackthorn, wild cherry, hawthorn), white or pale pink,
            // in clusters over the crown before its leaves are full.
            float blossomTree = step(frac(IN.misc.x * 13.71), 0.27 + saturate(_EvoBlossom - 1.0)) * _Deciduous;      // (above 1: the test, every broadleaf)
            // flowers are small: a fine grain of petals over the leaves, thicker in soft, rounded sprays. No square
            // cells (on dense leaf cards they showed as a white checkerboard), and the leaves' own shape is kept.
            float2 fuv = IN.uv_MainTex * 150.0 + IN.misc.x * 31.0;
            float grain = frac(sin(dot(floor(fuv), float2(27.13, 61.7))) * 43758.5453);
            float2 suv = IN.uv_MainTex * 5.0 + IN.misc.x * 9.0;
            float2 si = floor(suv), sf = frac(suv); sf = sf * sf * (3 - 2 * sf);
            float h00 = frac(sin(dot(si, float2(12.7, 78.3))) * 43758.5453), h10 = frac(sin(dot(si + float2(1, 0), float2(12.7, 78.3))) * 43758.5453);
            float h01 = frac(sin(dot(si + float2(0, 1), float2(12.7, 78.3))) * 43758.5453), h11 = frac(sin(dot(si + float2(1, 1), float2(12.7, 78.3))) * 43758.5453);
            float spray = lerp(lerp(h00, h10, sf.x), lerp(h01, h11, sf.x), sf.y);
            // each petal is a round fleck inside its grain cell, set off-centre (as squares, a camera right by the crown
            // saw a grey-white checkerboard)
            float2 jit = float2(frac(grain * 17.3), frac(grain * 29.1)) * 0.3 - 0.15;
            float fleck = 1.0 - smoothstep(0.3, 0.42, length(frac(fuv) - 0.5 - jit));
            // right up close the petal grain reads as a dot pattern on the leaf cards: let it fade within a few metres
            float nearCam = saturate((distance(_WorldSpaceCameraPos, IN.worldPos) - 4.0) / 8.0);
            float bloom = saturate(_EvoBlossom) * blossomTree * step(grain, 0.15 + 0.5 * spray) * fleck * (1.0 - turn) * nearCam;
            fixed3 petal = lerp(fixed3(0.95, 0.94, 0.92), fixed3(0.96, 0.82, 0.86), step(frac(IN.misc.x * 5.3), 0.4)) * (0.75 + lum * 0.6);
            c.rgb = lerp(c.rgb, petal, bloom * 0.9);
            // Winter: leaves drop (cut away), earliest trees first.
            c.a -= saturate(_EvoBare * 1.3 - IN.misc.x * 0.3) * _Deciduous * 1.2;
            // Grass dries to straw in hot summers and dies back in winter.
            fixed3 straw = fixed3(0.78, 0.68, 0.42) * (lum * 1.6 + 0.2);
            c.rgb = lerp(c.rgb, straw, saturate(_EvoDry + _EvoBare * 0.8) * _Grassy * (0.6 + IN.misc.x * 0.4));
            float leafGone = IN.misc.w;
            c.a -= leafGone * 1.5;
            float grassBlack = IN.burnt;
            c.rgb = lerp(c.rgb, fixed3(0.05, 0.045, 0.04), grassBlack);
            c.a -= grassBlack * 0.6;
            // Rain darkens leaves and grass a little.
            c.rgb *= 1.0 - _EvoWet * 0.15;
            // Snow settles on the upper side of leaves and needles.
            fixed3 lit = c.rgb;    // emission (translucency, sky light) from the plant's own colour, so snow does not glow
            float snow = _EvoSnow * saturate(IN.misc.y * 1.5 + 0.3) * (_Grassy > 0.5 ? 0.5 : 0.8) * _Outdoor;      // not on hair wisps or cave paintings
            c.rgb = lerp(c.rgb, fixed3(0.75, 0.77, 0.8), snow);
            // rime on grass blades and leaf edges on a frosty morning
            c.rgb = lerp(c.rgb, fixed3(0.82, 0.86, 0.9), _EvoFrost * (_Grassy > 0.5 ? 0.55 : 0.3) * saturate(IN.misc.y + 0.6) * _Outdoor);
            // Leaves that face down sit inside and under the crown: they get less light, which gives a tree depth.
            c.rgb *= lerp(1.0, lerp(0.62, 1.0, saturate(IN.misc.y * 0.6 + 0.6)), _Deciduous);
            o.Albedo = c.rgb;
            o.Alpha = c.a;
            o.Emission = lit * _Translucency * 0.22;
            // Instanced draws get no light probes, so add the sky and ground light here.
            o.Emission += lerp(lit, c.rgb, 0.5) * lerp(_EvoAmbGround.rgb, _EvoAmbSky.rgb, saturate(IN.misc.y * 0.5 + 0.5)) * _InstAmbient * 1.4;
        }
        ENDCG
    }
    FallBack "Legacy Shaders/Transparent/Cutout/VertexLit"
}
