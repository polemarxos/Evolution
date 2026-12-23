// Fur shells: the animal's own skinned mesh drawn several times, each layer pushed further out along the normal and
// cut to a scatter of hair tips that thin out towards the outside, so the outline goes soft and hairy up close.
// The mesh carries the coat colour in its vertex colours (alpha: how much the animal's tint applies) and the
// bind-pose position in uv3. One material per layer (_Layer 0..1).
Shader "Evolution/FurShell"
{
    Properties
    {
        _Layer ("Layer", Range(0,1)) = 0.5
        _Len ("Hair length (m)", Float) = 0.02
        _Tint ("Tint", Color) = (1,1,1,0)
        _HairScale ("Hairs per metre", Float) = 300
        _Fade ("Fade", Range(0,1)) = 1
        _TintAll ("Tint every coat part", Float) = 0
        _TintLight ("Tint the light part", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        LOD 200
        CGPROGRAM
        #pragma surface surf HalfLambert vertex:vert addshadow
        #pragma target 3.0
        float _Layer, _Len, _HairScale, _Fade, _TintAll, _TintLight; fixed4 _Tint;
        struct Input { float3 bpos; float4 color : COLOR; };
        half4 LightingHalfLambert(SurfaceOutput s, half3 lightDir, half atten)
        {
            half d = dot(s.Normal, lightDir) * 0.5 + 0.5;
            return half4(s.Albedo * _LightColor0.rgb * d * d * atten, 1);
        }
        float hash3(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
        void vert(inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            float perUnit = length(mul((float3x3)unity_ObjectToWorld, float3(0, 1, 0)));
            float3 bp = v.texcoord3.xyz; if (dot(bp, bp) < 1e-10) bp = v.vertex.xyz;
            o.bpos = bp * perUnit;
            o.color = v.color;
            float3 wn = UnityObjectToWorldNormal(v.normal);
            float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz + wn * _Len * _Layer;
            wp.y -= _Len * 0.35 * _Layer * _Layer;          // hair droops a little at the tips
            v.vertex.xyz = mul(unity_WorldToObject, float4(wp, 1)).xyz;
        }
        void surf(Input IN, inout SurfaceOutput o)
        {
            float3 cell = floor(IN.bpos * _HairScale);
            float h = hash3(cell) * 0.85 + hash3(floor(IN.bpos * _HairScale * 0.37)) * 0.15;
            clip(h - (_Layer * 0.92 + 0.06) - (1.0 - _Fade));
            // vertex alpha: 1 the main coat, 0.5 its lighter part (tint x1.6), 0.25 other coat parts (tinted only with _TintAll)
            float a = IN.color.a;
            float useTint = _Tint.a * (a > 0.75 ? 1.0 : a > 0.4 ? _TintLight : a > 0.2 ? _TintAll : 0.0);
            float3 tinted = _Tint.rgb * ((a > 0.4 && a < 0.75) ? 1.6 : 1.0);
            float3 col = lerp(IN.color.rgb, tinted, useTint);
            // roots in shadow, tips catching light
            o.Albedo = col * lerp(0.55, 1.08, _Layer) * (0.9 + hash3(cell + 7.0) * 0.2);
        }
        ENDCG
    }
    FallBack Off
}
