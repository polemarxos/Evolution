// The northern lights: a tall, slowly rippling curtain, green at the foot fading to violet at the top, added to the
// night sky. _Intensity 0 hides it.
Shader "Evolution/Aurora"
{
    Properties { _Intensity ("Intensity", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Intensity;
            float hash1(float x) { return frac(sin(x * 127.1) * 43758.5453); }
            float vnoise(float x) { float i = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(hash1(i), hash1(i + 1), f); }
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata_base v)
            {
                v2f o;
                float4 p = v.vertex;
                // the curtain sways along its length
                p.z += sin(v.texcoord.x * 18.0 + _Time.y * 0.15) * 60.0 * v.texcoord.y + sin(v.texcoord.x * 7.0 - _Time.y * 0.07) * 90.0;
                o.pos = UnityObjectToClipPos(p);
                o.uv = v.texcoord.xy;
                return o;
            }
            half4 frag (v2f i) : SV_Target
            {
                float u = i.uv.x, h = i.uv.y;
                // vertical rays that drift, strongest low down, fading out at the top and the ends
                float t = _Time.y;
                float rays = 0.5 + 0.5 * vnoise(u * 160.0 + t * 0.35) * (0.6 + 0.4 * vnoise(u * 23.0 - t * 0.1));
                rays *= 0.35 + 0.65 * smoothstep(0.15, 0.7, vnoise(u * 6.0 + t * 0.03));        // brighter folds and dim gaps
                float edge = 0.08 + 0.07 * vnoise(u * 40.0 + t * 0.2);                            // the ragged lower hem
                float foot = smoothstep(edge - 0.05, edge + 0.04, h) * pow(1.0 - h, 1.6) * (0.75 + 0.5 * vnoise(u * 9.0 + h * 3.0 - t * 0.05));
                float ends = saturate(u * 6.0) * saturate((1.0 - u) * 6.0);
                float3 col = lerp(float3(0.15, 1.0, 0.45), float3(0.55, 0.25, 0.9), saturate(h * 1.4 - 0.2));
                return half4(col * rays * foot * ends * _Intensity, 1);
            }
            ENDCG
        }
    }
}
