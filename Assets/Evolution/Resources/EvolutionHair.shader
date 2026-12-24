// Hair: the strand texture broken into fine locks running down from the crown (in world space about the person's
// pivot, so it works whatever axes the model came in), each lock its own shade, the shine broken up along the strands
// instead of one plastic highlight, and light showing through at the edges.
Shader "Evolution/Hair"
{
    Properties
    {
        _Color ("Colour", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0,1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.0
        sampler2D _MainTex; fixed4 _Color; half _Glossiness;
        float4 _EvoHead, _EvoHeadF, _EvoFaceC;      // CreatureView.Faces: the face, and (.y) grey at the temples
        struct Input { float2 uv_MainTex; float3 rel; float3 viewDir; float3 worldPos; };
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
            float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
            o.rel = wp - float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23);
        }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 tex = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            // strands: very fine across, long downwards; locks: a coarser shade over them
            float s = vnoise3(IN.rel * float3(900.0, 30.0, 900.0)) * 0.6 + vnoise3(IN.rel * float3(2200.0, 70.0, 2200.0)) * 0.4;
            float lock = vnoise3(IN.rel * float3(90.0, 8.0, 90.0));
            float3 c = tex.rgb * (0.72 + s * 0.4) * (0.85 + lock * 0.3);
            float rim = pow(1.0 - saturate(dot(normalize(IN.viewDir), o.Normal)), 2.5);
            // greying first at the temples and over the ears
            if (_EvoHead.w > 0.01 && _EvoFaceC.y > 0.001)
            {
                float3 rel = IN.worldPos - _EvoHead.xyz; float r = _EvoHead.w;
                float3 F = normalize(_EvoHeadF.xyz), R = normalize(cross(float3(0, 1, 0), F));
                float ax = abs(dot(rel, R)) / r, u = rel.y / r, f = dot(rel, F) / r;
                float temple = saturate((ax - 0.5) * 4.0) * saturate(1.0 - abs(u - 0.15) / 0.45) * saturate((f + 0.5) * 2.0);
                float grey = dot(c, float3(0.3, 0.59, 0.11));
                c = lerp(c, float3(0.62, 0.61, 0.6) * (0.75 + s * 0.5) + grey * 0.1, saturate(temple * (0.4 + 0.6 * vnoise3(IN.rel * 300.0))) * _EvoFaceC.y);
            }
            o.Albedo = c * (1.0 + rim * 0.35);
            o.Smoothness = _Glossiness * (0.55 + s * 0.7);
            o.Metallic = 0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
