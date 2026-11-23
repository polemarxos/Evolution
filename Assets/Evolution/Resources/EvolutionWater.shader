// Water: moving waves, sky reflections (Fresnel), sun glints, colour that deepens with depth,
// foam where it meets the shore, and ice (with snow on it) when ponds freeze.
Shader "Evolution/Water"
{
    Properties
    {
        _Color ("Shallow", Color) = (0.12,0.42,0.42,1)
        _Deep ("Deep", Color) = (0.015,0.09,0.16,1)
        _Ice ("Ice", Range(0,1)) = 0
        _WaveScale ("Wave size", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            fixed4 _Color, _Deep;
            float _Ice, _WaveScale;
            float _EvoSnow;
            float4 _EvoSkyZenith, _EvoSkyHorizon;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 wp : TEXCOORD0;
                float4 sp : TEXCOORD1;
                float eye : TEXCOORD2;
                UNITY_FOG_COORDS(3)
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.sp = ComputeScreenPos(o.pos);
                COMPUTE_EYEDEPTH(o.eye);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1,0)), f.x), lerp(hash(i + float2(0,1)), hash(i + float2(1,1)), f.x), f.y);
            }

            // Slope of the water surface from a sum of travelling waves plus small ripples.
            static const float2 D[5] = { float2(0.8, 0.6), float2(-0.5, 0.86), float2(0.98, -0.2), float2(-0.7, -0.7), float2(0.2, 0.98) };
            static const float K[5] = { 0.09, 0.17, 0.33, 0.61, 1.13 };
            static const float A[5] = { 0.35, 0.18, 0.08, 0.035, 0.016 };

            float2 WaveSlope(float2 p, float t)
            {
                float2 g = 0;
                [unroll] for (int i = 0; i < 5; i++)
                {
                    float k = K[i] / _WaveScale;
                    float ph = dot(D[i], p) * k + t * sqrt(9.8 * k);
                    g += D[i] * (A[i] * _WaveScale) * k * cos(ph);
                }
                float2 q = p * 1.7 + float2(t * 0.6, t * 0.4);
                float n0 = vnoise(q), nx = vnoise(q + float2(0.15, 0)), nz = vnoise(q + float2(0, 0.15));
                g += float2(nx - n0, nz - n0) * 0.9;
                return g;
            }

            float3 SkyColour(float3 r)
            {
                float h = saturate(r.y);
                return lerp(_EvoSkyHorizon.rgb, _EvoSkyZenith.rgb, pow(h, 0.45));
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float t = _Time.y;
                float3 V = normalize(_WorldSpaceCameraPos - i.wp);
                float dist = length(_WorldSpaceCameraPos - i.wp);
                float2 g = WaveSlope(i.wp.xz, t) * lerp(1.0, 0.25, saturate(dist / 900));   // calmer far away (no shimmer)
                float3 n = normalize(float3(-g.x, 1, -g.y));

                float sceneZ = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.sp)));
                float depth = max(0, sceneZ - i.eye);
                float deep = 1 - exp(-depth * 0.22);

                float3 L = normalize(_WorldSpaceLightPos0.xyz);
                float3 ambient = ShadeSH9(float4(0, 1, 0, 1));
                float3 lightCol = _LightColor0.rgb;
                float3 body = lerp(_Color.rgb, _Deep.rgb, deep) * (ambient + lightCol * saturate(L.y) * 0.6);
                // Light scattering through the crest of waves.
                body += _Color.rgb * lightCol * saturate(dot(-V, L) * 0.5 + 0.5) * pow(saturate(g.x * 0.5 + 0.5), 4) * 0.25;

                float ndv = saturate(dot(n, V));
                float fres = 0.02 + 0.98 * pow(1 - ndv, 5);
                float3 refl = SkyColour(reflect(-V, n));
                float3 col = lerp(body, refl, fres);

                float3 H = normalize(L + V);
                float spec = pow(saturate(dot(n, H)), 600) * 6 + pow(saturate(dot(n, H)), 60) * 0.15;
                col += lightCol * spec * saturate(L.y * 4);

                // Foam along the shore and around rocks.
                float foamN = vnoise(i.wp.xz * 0.9 + float2(t * 0.3, -t * 0.2)) * vnoise(i.wp.xz * 2.3 - t * 0.4);
                float shore = saturate(1 - depth / 1.4);
                float foam = saturate(shore * (0.55 + foamN * 1.4) - 0.25) * (1 - _Ice);
                foam += saturate(shore * 2.5 - 2.1) * 0.6 * (1 - _Ice);
                col = lerp(col, float3(0.92, 0.95, 0.95) * (ambient + lightCol * 0.8), saturate(foam));

                float alpha = saturate(0.25 + deep * 0.85 + fres * 0.6 + foam);
                alpha *= saturate(depth * 3);       // soft edge where water meets ground

                // Ice: pale, cracked, slightly glossy; snow settles on it.
                if (_Ice > 0.01)
                {
                    float cracks = smoothstep(0.02, 0.0, abs(vnoise(i.wp.xz * 0.35) - 0.5)) * 0.25;
                    float3 ice = float3(0.72, 0.82, 0.88) * (ambient + lightCol * saturate(L.y) * 0.9) - cracks;
                    ice += lightCol * pow(saturate(dot(float3(0,1,0), H)), 200) * 1.5;
                    ice = lerp(ice, float3(0.95, 0.96, 1.0) * (ambient + lightCol * saturate(L.y)), saturate(_EvoSnow * 1.2));
                    float edge = saturate(_Ice * 1.3 - (1 - saturate(depth * 0.5)) * 0.3);
                    col = lerp(col, ice, edge);
                    alpha = lerp(alpha, 0.97 * saturate(depth * 3), edge);
                }

                fixed4 o = fixed4(col, alpha);
                UNITY_APPLY_FOG(i.fogCoord, o);
                return o;
            }
            ENDCG
        }
    }
}
