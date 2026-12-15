// Water as it looks in nature:
// - the surface is shaped by two layers of real ocean waves (a normal map made from a wind-driven wave spectrum) and
//   fine ripples, stronger when the wind blows;
// - you see the sea floor through it, bent by the waves (refraction), with sunlight caustics dancing on it in the
//   shallows, while depth swallows the light colour by colour (red first, so deep water turns blue-green);
// - the sky and the sun are mirrored on it by the Fresnel law (little at your feet, a lot at the horizon);
// - waves run in and break into foam along the shore; ponds can freeze and collect snow.
Shader "Evolution/Water"
{
    Properties
    {
        _Color ("Scatter (colour of the water body)", Color) = (0.05,0.32,0.34,1)
        _Deep ("Deep", Color) = (0.01,0.06,0.10,1)
        _Absorb ("Absorption per metre (rgb)", Vector) = (0.45,0.09,0.06,0)
        _Ice ("Ice", Range(0,1)) = 0
        _WaveScale ("Wave size", Float) = 1
        _Swell ("Swell normals", 2D) = "bump" {}
        _Ripple ("Ripple normals", 2D) = "bump" {}
        _Surf ("Waves breaking on the shore", Range(0,1)) = 1
        _Flow ("River (flows along the mesh)", Range(0,1)) = 0
        _Calm ("Still water (a pond)", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        GrabPass { "_WaterBG" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            fixed4 _Color, _Deep;
            float4 _Absorb;
            float _Ice, _WaveScale, _Surf, _Flow, _Calm;
            float _EvoSnow, _EvoWind;
            float4 _EvoMoonDir;      // xyz towards the moon, w its light (0 by day)
            float4 _EvoWindDir;
            float4 _EvoSkyZenith, _EvoSkyHorizon;
            sampler2D _Swell, _Ripple, _WaterBG;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 wp : TEXCOORD0;
                float4 sp : TEXCOORD1;
                float4 gp : TEXCOORD2;
                float eye : TEXCOORD3;
                UNITY_FOG_COORDS(4)
                float3 flow : TEXCOORD5;     // xz: direction the river runs, z... speed
            };

            v2f vert (appdata_full v)
            {
                v2f o;
                o.flow = float3(v.color.r * 2 - 1, v.color.g * 2 - 1, v.color.b * 3);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.sp = ComputeScreenPos(o.pos);
                o.gp = ComputeGrabScreenPos(o.pos);
                COMPUTE_EYEDEPTH(o.eye);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float2 IceHash(float2 p) { p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3))); return frac(sin(p) * 43758.5453); }
            // distance to the nearest border between Voronoi cells: the cracks between ice plates
            float IceEdge(float2 x, out float cell)
            {
                float2 n = floor(x), f = frac(x), mg = 0, mr = 0; float md = 8;
                for (int j = -1; j <= 1; j++) for (int k = -1; k <= 1; k++)
                {
                    float2 g = float2(k, j), r = g + IceHash(n + g) - f; float d = dot(r, r);
                    if (d < md) { md = d; mr = r; mg = g; }
                }
                cell = IceHash(n + mg + 31.7).x;
                md = 8;
                for (int j2 = -2; j2 <= 2; j2++) for (int k2 = -2; k2 <= 2; k2++)
                {
                    float2 g = mg + float2(k2, j2), r = g + IceHash(n + g) - f;
                    if (dot(mr - r, mr - r) > 1e-5) md = min(md, dot(0.5 * (mr + r), normalize(r - mr)));
                }
                return md;
            }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1,0)), f.x), lerp(hash(i + float2(0,1)), hash(i + float2(1,1)), f.x), f.y);
            }

            // Light focused by the waves onto the bottom: bright, sharp, moving net of lines.
            float Caustic(float2 p, float t)
            {
                float c = 0;
                [unroll] for (int k = 0; k < 2; k++)
                {
                    float2 q = p * (k == 0 ? 0.55 : 0.9) + float2(t * 0.11, -t * 0.07) * (k == 0 ? 1 : -1.3);
                    float2 i = floor(q), f = frac(q);
                    float d1 = 9, d2 = 9;
                    [unroll] for (int y = -1; y <= 1; y++)
                    [unroll] for (int x = -1; x <= 1; x++)
                    {
                        float2 cell = float2(x, y);
                        float2 r = cell + 0.5 + 0.45 * sin(t * 0.6 + 6.2831 * float2(hash(i + cell), hash(i + cell + 17.3))) - f;
                        float d = dot(r, r);
                        if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d;
                    }
                    c += pow(saturate(1 - (sqrt(d2) - sqrt(d1)) * 3.2), 6);
                }
                return c * 0.5;
            }

            float3 SkyColour(float3 r)
            {
                float h = saturate(r.y);
                return lerp(_EvoSkyHorizon.rgb, _EvoSkyZenith.rgb, pow(h, 0.45));
            }

            float3 UnpackN(float4 t) { float3 n = UnpackNormal(t); return float3(n.x, n.z, n.y); }   // texture xy -> world xz

            fixed4 frag (v2f i) : SV_Target
            {
                float t = _Time.y;
                float3 toCam = _WorldSpaceCameraPos - i.wp;
                float dist = length(toCam);
                float3 V = toCam / dist;
                float wind = 0.55 + _EvoWind * 1.2;
                float2 wd = normalize(_EvoWindDir.xz + float2(0.0001, 0));

                // ---- surface normal: two swell layers moving with the wind, ripples on top
                float s = 1.0 / (36.0 * _WaveScale);
                float3 n1, n2, n3, n4;
                if (_Flow > 0.5)
                {
                    // a river: the surface pattern streams downstream (two phases blended so it never stretches)
                    float2 fv = i.flow.xy * i.flow.z;
                    float ph0 = frac(t * 0.35), ph1 = frac(t * 0.35 + 0.5);
                    float wgt = abs(1 - 2 * ph0);
                    float2 uv = i.wp.xz * 0.25;
                    float3 a0 = UnpackN(tex2D(_Ripple, uv - fv * ph0 * 1.4)), a1 = UnpackN(tex2D(_Ripple, uv - fv * ph1 * 1.4 + 0.5));
                    float3 b0 = UnpackN(tex2D(_Ripple, uv * 2.3 - fv * ph0 * 3.0)), b1 = UnpackN(tex2D(_Ripple, uv * 2.3 - fv * ph1 * 3.0 + 0.25));
                    n1 = lerp(a1, a0, wgt) * 0.8; n2 = float3(0, 1, 0) * 0; n3 = lerp(b1, b0, wgt); n4 = float3(0, 1, 0) * 0;
                }
                else
                {
                    n1 = UnpackN(tex2D(_Swell, i.wp.xz * s + wd * t * 0.018));
                    n2 = UnpackN(tex2D(_Swell, i.wp.xz * s * 1.9 + float2(-wd.y, wd.x) * t * 0.027 + 0.37));
                    n3 = UnpackN(tex2D(_Ripple, i.wp.xz * 0.22 + wd * t * 0.05));
                    n4 = UnpackN(tex2D(_Ripple, i.wp.xz * 0.53 - wd * t * 0.08 + 0.61));
                }
                float near = saturate(1 - dist / 140);
                float2 slope = (n1.xz + n2.xz * 0.6) * wind + (n3.xz + n4.xz * 0.7) * near * (0.4 + _EvoWind * 0.6);
                slope *= lerp(1.0, 0.35, saturate(dist / 1200));          // far water looks calmer
                slope *= 1 - _Ice;
                // a pond is sheltered: no swell, only fine ripples that come and go with the breeze, so it mirrors the sky and trees
                if (_Calm > 0.5)
                {
                    float gust = saturate(vnoise(i.wp.xz * 0.04 + wd * t * 0.06) * 1.6 - 0.35) * (0.3 + _EvoWind * 0.7);
                    slope = (n3.xz + n4.xz * 0.6) * (0.05 + gust * 0.22) * (0.5 + near * 0.5) * (1 - _Ice);
                }
                float3 n = normalize(float3(-slope.x, 1, -slope.y) * float3(0.55, 1, 0.55));

                // ---- what is under the water
                float sceneZ = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.sp)));
                float thick0 = max(0, sceneZ - i.eye);
                float2 refr = n.xz * 0.06 * saturate(thick0 * 0.5);
                float4 gp = i.gp; gp.xy += refr * gp.w;
                float4 sp = i.sp; sp.xy += refr * sp.w;
                float sceneZr = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(sp)));
                if (sceneZr < i.eye) { gp = i.gp; sceneZr = sceneZ; }     // the offset landed on something in front: no bending there
                float thick = max(0, sceneZr - i.eye) * (dist / max(i.eye, 0.01));   // path length through the water
                float depthV = max(0, sceneZr - i.eye) * saturate(i.eye / max(dist, 0.01)) ;  // roughly the vertical depth
                float3 bg = tex2Dproj(_WaterBG, UNITY_PROJ_COORD(gp)).rgb;

                float3 L = normalize(_WorldSpaceLightPos0.xyz);
                float3 lightCol = _LightColor0.rgb;
                float3 ambient = ShadeSH9(float4(0, 1, 0, 1));

                // sunlight caustics on the floor of shallow water
                float3 bottom = i.wp - V * thick;
                float caus = Caustic(bottom.xz, t) * saturate(1 - depthV / 4.5) * saturate(depthV * 3) * saturate(L.y * 3) * (1 - _Ice);
                bg *= 1 + caus * 1.6 * lightCol;

                // light lost and coloured on the way through the water (Beer-Lambert), and light scattered back by the water itself
                float3 trans = exp(-_Absorb.rgb * thick);
                float3 scatter = lerp(_Color.rgb, _Deep.rgb, saturate(1 - exp(-thick * 0.08))) * (ambient * 0.9 + lightCol * saturate(L.y) * 0.45);
                float3 body = bg * trans + scatter * (1 - trans);
                // sun glowing through the back of steep waves
                body += _Color.rgb * lightCol * pow(saturate(dot(-V, L) * 0.5 + 0.5), 3) * saturate(slope.x * 0.8 + 0.2) * 0.15 * saturate(thick * 0.3);

                // ---- reflection: sky and sun, by Fresnel (water F0 = 0.02)
                float ndv = saturate(dot(n, V));
                float fres = 0.02 + 0.98 * pow(1 - ndv, 5);
                fres = lerp(fres, 1, saturate((dist - 1500) / 4000) * 0.5);
                float3 refl = SkyColour(reflect(-V, n));
                float3 col = lerp(body, refl, fres);
                float3 H = normalize(L + V);
                float nh = saturate(dot(n, H));
                float rough = 0.06 + _EvoWind * 0.04;
                float a2 = rough * rough;
                float dd = nh * nh * (a2 - 1) + 1;
                float ggx = a2 / (3.14159 * dd * dd);
                col += lightCol * ggx * 0.25 * fres * 4 * saturate(L.y * 5);
                // the moon's path on the water at night: a narrow glint broken up by the ripples
                {
                    float3 Hm = normalize(_EvoMoonDir.xyz + V);
                    float nhm = saturate(dot(n, Hm));
                    float am2 = 0.0016;
                    float ddm = nhm * nhm * (am2 - 1) + 1;
                    col += float3(0.75, 0.82, 1.0) * _EvoMoonDir.w * (am2 / (3.14159 * ddm * ddm)) * 0.006 * fres * 4 * saturate(_EvoMoonDir.y * 5) * (1 - _Ice);
                }

                // ---- shore: lines of breaking waves running in, foam on the beach, wet sheen at the edge
                float shoreD = saturate(1 - depthV / 2.2);
                float phase = depthV * 2.6 + t * 1.25 + vnoise(i.wp.xz * 0.05) * 6;
                float crest = pow(saturate(sin(phase) * 0.5 + 0.5), 9);
                float foamTex = vnoise(i.wp.xz * 1.3 + float2(t * 0.2, -t * 0.15)) * vnoise(i.wp.xz * 3.1 - t * 0.3);
                float foam = crest * shoreD * saturate(foamTex * 2.2 + 0.25) * _Surf;
                foam += saturate(1 - depthV / 0.35) * saturate(foamTex * 2.5 - 0.3) * 0.8 * _Surf;
                foam += saturate(slope.x * 0.9 - 0.85) * _EvoWind * 0.8 * (1 - near * 0.5) * (1 - _Calm);   // whitecaps in strong wind (not on ponds)
                foam = saturate(foam) * (1 - _Ice);
                col = lerp(col, float3(0.9, 0.93, 0.94) * (ambient + lightCol * saturate(L.y) * 0.9), foam);
                // soft edge where the water meets the ground
                col = lerp(bg, col, saturate(depthV * 4));

                // ---- ice on ponds in winter: pale, cracked, glossy, with snow settling on it
                if (_Ice > 0.01)
                {
                    // the sheet grows out from the bank (the shallows freeze first) with a ragged front, and thaws back
                    // the same way. New ice is thin, dark and clear over the water; it greys as it thickens, with a faint
                    // net of cracks (warped, so they wander like real ones). Snow covers thick ice in drifts.
                    float2 wq = i.wp.xz * 0.3;
                    wq += float2(vnoise(i.wp.xz * 0.11) - 0.5, vnoise(i.wp.xz * 0.11 + 17.3) - 0.5) * 1.6;
                    float cellR, cellR2;
                    float e1 = IceEdge(wq, cellR);
                    float e2 = IceEdge(wq * 4.3 + 7.3, cellR2);
                    float shallow = 1 - saturate(depthV * 0.4);
                    float front = _Ice * 1.35 - (1 - shallow) * 0.9 + (vnoise(i.wp.xz * 0.35) - 0.5) * 0.35 + (cellR - 0.5) * 0.12;
                    float plate = smoothstep(0.0, 0.05, front);
                    float thick = saturate(front * 1.6);
                    float cracks = smoothstep(0.018, 0.0, e1) * (0.35 + 0.25 * thick) + smoothstep(0.01, 0.0, e2) * 0.15 * thick;
                    float3 lit = ambient + lightCol * saturate(L.y) * 0.9;
                    float3 iceAlb = lerp(float3(0.08, 0.11, 0.13), float3(0.32, 0.37, 0.41), thick);
                    float3 ice = lerp(col * 0.6, iceAlb * lit, lerp(0.45, 0.85, thick)) * (1 - cracks * 0.5);
                    ice += lightCol * pow(saturate(dot(float3(0,1,0), H)), 300) * 0.6 * (1 - _EvoSnow);
                    float drift = saturate(_EvoSnow * 1.4 - 0.15 + (vnoise(i.wp.xz * 0.6) - 0.5) * 0.5) * thick;
                    ice = lerp(ice, float3(0.6, 0.62, 0.65) * lit * (0.92 + vnoise(i.wp.xz * 2.1) * 0.08), drift);
                    col = lerp(col, ice, plate);
                }

                fixed4 o = fixed4(col, 1);
                UNITY_APPLY_FOG(i.fogCoord, o);
                return o;
            }
            ENDCG
        }
    }
}
