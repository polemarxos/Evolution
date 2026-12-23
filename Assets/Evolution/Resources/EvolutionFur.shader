// An animal's coat: the model's flat colour broken into fine hair streaks laid along the body, lighter on the belly
// (countershading), darker where the hair parts, with a soft sheen at grazing angles as light catches the hair tips.
// uv3 holds the bind-pose position (set by CreatureView), so the pattern stays on the body as the legs move.
Shader "Evolution/Fur"
{
    Properties
    {
        _Color ("Colour", Color) = (1,1,1,1)
        _Belly ("Belly lighter", Range(0,1)) = 0.25
        _Streak ("Streak strength", Range(0,1)) = 0.3
        _HairScale ("Hairs per metre", Float) = 260
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.0
        fixed4 _Color; float _Belly, _Streak, _HairScale;
        struct Input { float3 bpos; float3 onrm; float3 viewDir; };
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
            float3 bp = v.texcoord3.xyz; if (dot(bp, bp) < 1e-10) bp = v.vertex.xyz;
            o.bpos = bp * perUnit;                       // metres in the body's own resting shape
            o.onrm = UnityObjectToWorldNormal(v.normal);
        }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 p = IN.bpos * _HairScale;
            // hair lies along the body: streaks long in z, fine across
            float s = vnoise3(p * float3(1.0, 1.0, 0.12)) * 0.6 + vnoise3(p * float3(2.3, 2.3, 0.3)) * 0.4;
            float clump = vnoise3(IN.bpos * 22.0);
            float shade = 1.0 - _Streak * (1.0 - s) - 0.12 * (1.0 - clump);
            float belly = saturate(-IN.onrm.y * 1.4 - 0.1);
            float3 c = _Color.rgb * shade;
            c = lerp(c, max(c, lerp(_Color.rgb, float3(0.9, 0.86, 0.78), 0.55)), belly * _Belly);
            float rim = pow(1.0 - saturate(dot(normalize(IN.viewDir), o.Normal)), 3.0);
            o.Albedo = c * (1.0 + rim * 0.45);
            o.Smoothness = 0.12 + s * 0.08;
            o.Metallic = 0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
