// Snow lying on an animal's back: a shell of the animal's own skinned mesh, pushed out a centimetre along the normal,
// drawn only where the surface faces up and the snow has built up (_Cover), with a ragged noisy edge.
Shader "Evolution/SnowCover"
{
    Properties
    {
        _Cover ("Cover", Range(0,1)) = 0
        _Push ("Push (m)", Float) = 0.012
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Lambert vertex:vert
        #pragma target 3.0
        float _Cover, _Push;
        struct Input { float up; float3 opos; };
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
            float3 wn = UnityObjectToWorldNormal(v.normal);
            o.up = wn.y;
            float perUnit = length(mul((float3x3)unity_ObjectToWorld, float3(0, 1, 0)));
            o.opos = v.vertex.xyz * perUnit;      // metres in the body's own space: the pattern stays put as it walks
            float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz + wn * _Push * saturate(wn.y * 2.0);
            v.vertex.xyz = mul(unity_WorldToObject, float4(wp, 1)).xyz;
        }
        void surf(Input IN, inout SurfaceOutput o)
        {
            float n = vnoise3(IN.opos * 9.0) * 0.65 + vnoise3(IN.opos * 26.0) * 0.35;
            float cover = saturate(IN.up * 2.2 - 0.8) * _Cover * 1.7 - (1.0 - n) * 0.75;
            clip(cover - 0.15);
            o.Albedo = float3(0.8, 0.82, 0.86) * (0.88 + n * 0.12);
        }
        ENDCG
    }
    FallBack Off
}
