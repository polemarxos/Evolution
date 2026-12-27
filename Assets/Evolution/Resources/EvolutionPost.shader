// The camera's finishing pass: height fog with sunlit haze, light shafts through trees and clouds,
// bloom on bright fire and sky, filmic (ACES) tone mapping, colour grading, vignette and fine film grain.
Shader "Hidden/Evolution/Post"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Bloom, _Shafts, _AO, _DofTex;
    float4 _DoF;
    float4 _MainTex_TexelSize;
    UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
    float4 _Threshold;           // x threshold, y knee, z clamp
    float _SampleScale;
    float4 _SunScreen;           // xy sun position on screen, z visible (0-1)
    float4 _SunColor, _FogColor;
    float _Haze;
    float4 _FogParams;           // x density, y falloff, z base height, w sun scatter
    float4 _Grade;               // x exposure, y contrast, z saturation, w warmth
    float4 _Tone;                // photo filter: rgb tint of a toned print, a = how much (0 none)
    float4 _Extras;              // x bloom, y vignette, z grain, w shafts
    float4 _CornerBL, _CornerBR, _CornerTL, _CornerTR;
    float4 _CamPos, _SunDir;
    float4 _AOParams;            // x radius (m), y projection scale, z strength, w on
    float4 _AOTexel;             // texel size of the AO buffer

    float3 ViewRay(float2 uvd) { return lerp(lerp(_CornerBL.xyz, _CornerBR.xyz, uvd.x), lerp(_CornerTL.xyz, _CornerTR.xyz, uvd.x), uvd.y); }
    // Position relative to the camera, in world units.
    float3 PosAt(float2 uvd, out float eye)
    {
        eye = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uvd, 0, 0)));
        return ViewRay(uvd) * eye;
    }

    struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 uvd : TEXCOORD1; };
    v2f vert (appdata_img v)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.uv = v.texcoord;
        o.uvd = v.texcoord;
        #if UNITY_UV_STARTS_AT_TOP
        if (_MainTex_TexelSize.y < 0) o.uvd.y = 1 - o.uvd.y;
        #endif
        return o;
    }

    half3 Prefilter(half3 c)
    {
        half br = max(c.r, max(c.g, c.b));
        half rq = clamp(br - _Threshold.x + _Threshold.y, 0, 2 * _Threshold.y);
        rq = rq * rq / (4 * _Threshold.y + 1e-4);
        half w = max(rq, br - _Threshold.x) / max(br, 1e-4);
        return min(c * w, _Threshold.z);
    }
    half3 Box(float2 uv, float d)
    {
        float4 o = _MainTex_TexelSize.xyxy * float4(-d, -d, d, d);
        return (tex2D(_MainTex, uv + o.xy).rgb + tex2D(_MainTex, uv + o.zy).rgb + tex2D(_MainTex, uv + o.xw).rgb + tex2D(_MainTex, uv + o.zw).rgb) * 0.25;
    }
    half3 ACES(half3 x)
    {
        x *= 0.6;
        return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14));
    }
    float hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
    float4 _FogBanks;            // x how patchy (0 even fog), yz drift with the wind (m)
    float vnoise(float2 p)
    {
        float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
        return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y);
    }
    // Banks of fog a few hundred metres across, rolling slowly with the wind: thick in some places, thin in others.
    float FogPatch(float2 xz)
    {
        float2 p = (xz + _FogBanks.yz) / 260.0;
        float n = vnoise(p) * 0.65 + vnoise(p * 2.3 + 7.1) * 0.35;
        return smoothstep(0.32, 0.68, n);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        // 0: bloom prefilter
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment f
            half4 f (v2f i) : SV_Target { half3 b = Prefilter(Box(i.uv, 1)); if (any(b != b)) b = 0; return half4(b, 1); }
        ENDCG }
        // 1: downsample
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment f
            half4 f (v2f i) : SV_Target { return half4(Box(i.uv, 1), 1); }
        ENDCG }
        // 2: upsample the smaller level (_MainTex) and add the larger one (_BaseTex)
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment f
            sampler2D _BaseTex;
            half4 f (v2f i) : SV_Target { return half4(tex2D(_BaseTex, i.uv).rgb + Box(i.uv, _SampleScale * 0.5), 1); }
        ENDCG }
        // 3: composite
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment f
            #pragma target 3.0
            half4 f (v2f i) : SV_Target
            {
                // heat haze: on hot still afternoons the air shimmers over the distant ground
                float2 suv = i.uv;
                if (_Haze > 0.001)
                {
                    float hraw = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.uvd);
                    float hfar = saturate((LinearEyeDepth(hraw) - 40) / 300) * step(Linear01Depth(hraw), 0.995);
                    float wob = sin(i.uv.y * 340 + _Time.y * 9) * 0.6 + sin(i.uv.y * 610 - _Time.y * 13 + i.uv.x * 40) * 0.4;
                    suv.x += wob * 0.0012 * _Haze * hfar;
                }
                half3 c = tex2D(_MainTex, suv).rgb;
                if (any(c != c)) c = tex2D(_MainTex, i.uv + float2(_MainTex_TexelSize.x * 2, 0)).rgb;
                if (any(c != c)) c = tex2D(_MainTex, i.uv - float2(0, _MainTex_TexelSize.y * 2)).rgb;
                // Ambient occlusion: creases, grass roots, the ground under rocks and the inside of the cave darken.
                if (_AOParams.w > 0.5) { half ao = tex2D(_AO, i.uv).r; c *= (ao == ao) ? lerp(0.45, 1, saturate(ao)) : 1; }   // occlusion darkens creases, never to black

                // Height fog: thicker in valleys and over water, glowing towards the sun.
                float raw = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.uvd);
                float eye = LinearEyeDepth(raw);
                // depth of field: what is nearer or farther than the focus goes soft, like a real lens
                if (_DoF.w > 0.5)
                {
                    float coc = saturate(abs(eye - _DoF.y) / _DoF.z - 0.15) * _DoF.x;
                    half3 soft = tex2D(_DofTex, suv).rgb;
                    if (all(soft == soft)) c = lerp(c, soft, coc);
                }
                float far01 = Linear01Depth(raw);
                float3 ray = lerp(lerp(_CornerBL.xyz, _CornerBR.xyz, i.uvd.x), lerp(_CornerTL.xyz, _CornerTR.xyz, i.uvd.x), i.uvd.y);
                float3 dir = normalize(ray);
                float dist = length(ray * eye);
                float dy = ray.y * eye;
                float k = _FogParams.y;
                float camH = _CamPos.y - _FogParams.z;
                float integ = _FogParams.x * exp(-k * camH) * dist * (abs(k * dy) > 0.001 ? (1 - exp(-k * dy)) / (k * dy) : 1);
                if (_FogBanks.x > 0.01)
                {
                    float reach = min(dist, 900);
                    float2 o = _CamPos.xz, dxz = dir.xz * reach;
                    float patch = (FogPatch(o + dxz * 0.15) + FogPatch(o + dxz * 0.4) + FogPatch(o + dxz * 0.75) + FogPatch(o + dxz)) * 0.25;
                    integ *= lerp(1, 0.15 + patch * 2.1, _FogBanks.x);
                }
                float fog = 1 - exp(-max(integ, 0));
                if (far01 > 0.995) fog *= saturate(1 - dir.y * 6) * 0.7;           // sky: only haze at the horizon
                float sunAmt = pow(saturate(dot(dir, _SunDir.xyz)), 8);
                half3 fogCol = _FogColor.rgb + _SunColor.rgb * _FogParams.w * sunAmt;
                c = lerp(c, fogCol, fog);

                c += tex2D(_Bloom, i.uv).rgb * _Extras.x;
                c += tex2D(_Shafts, i.uv).rgb * _SunColor.rgb * _Extras.w;

                c *= _Grade.x;
                c *= half3(1 + _Grade.w * 0.06, 1, 1 - _Grade.w * 0.08);       // white balance
                c = ACES(c);
                half l = dot(c, half3(0.2126, 0.7152, 0.0722));
                c = lerp(l.xxx, c, _Grade.z);
                c *= lerp(half3(0.95, 0.985, 1.05), half3(1.01, 1.0, 0.98), saturate(l * 1.8));   // cool shadows, warm light, like film
                c = saturate((c - 0.5) * _Grade.y + 0.5);
                c = lerp(c, dot(c, half3(0.2126, 0.7152, 0.0722)) * _Tone.rgb, _Tone.a);
                if (any(c != c)) c = half3(0.5, 0.5, 0.5);      // never show a NaN pixel as a black dot

                float2 d = i.uv - 0.5;
                c *= 1 - dot(d, d) * _Extras.y;
                // grain only where there is light to carry it: added flat, it showed as grey snow over a night scene
                // (the output is linear, so a tiny step near black is a large one on screen)
                half lg = dot(c, half3(0.2126, 0.7152, 0.0722));
                c += (hash(i.uv * _ScreenParams.xy + frac(_Time.y * 7.3)) - 0.5) * _Extras.z * saturate(lg * 2.5);
                c = max(c, 0);
                return half4(c, 1);
            }
        ENDCG }
        // 4: light shaft source: bright, unblocked sky near the sun
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment f
            half4 f (v2f i) : SV_Target
            {
                float raw = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.uvd);
                float sky = step(0.995, Linear01Depth(raw));
                half3 c = tex2D(_MainTex, i.uv).rgb;
                float2 d = (i.uv - _SunScreen.xy) * float2(_ScreenParams.x / _ScreenParams.y, 1);
                float near = saturate(1 - length(d) * 1.6);
                half br = max(0, dot(c, half3(0.3, 0.5, 0.2)) - 0.4);
                return half4(sky * near * near * br * _SunScreen.z, 0, 0, 1).rrrr;
            }
        ENDCG }
        // 5: radial blur towards the sun
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment f
            half4 f (v2f i) : SV_Target
            {
                float2 stp = (_SunScreen.xy - i.uv) * _SampleScale / 16;
                float2 uv = i.uv;
                half acc = 0, w = 1;
                [unroll] for (int s = 0; s < 16; s++) { acc += tex2Dlod(_MainTex, float4(uv, 0, 0)).r * w; w *= 0.94; uv += stp; }
                return (acc / 9).xxxx;
            }
        ENDCG }
            // 6: ambient occlusion at half resolution (screen-space, normals from the depth buffer)
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment f
            #pragma target 3.0
            half4 f (v2f i) : SV_Target
            {
                float raw = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.uvd);
                if (Linear01Depth(raw) > 0.995) return half4(1, 1, 0, 0);
                float eye;
                float3 P = PosAt(i.uvd, eye);
                float3 cr = cross(ddy(P), ddx(P));
                if (dot(cr, cr) < 1e-14) return half4(1, eye / 1000, 0, 0);     // flat-on depth step: no normal, no occlusion (avoids NaN black dots)
                float3 N = cr * rsqrt(dot(cr, cr));
                if (dot(N, P) > 0) N = -N;                       // face the camera
                float rad = _AOParams.x * (1 + eye * 0.004);
                float r = min(rad * _AOParams.y / eye, 0.12);    // radius in screen heights
                float ang = hash(i.uv * _ScreenParams.xy) * 6.2831;
                float occ = 0;
                [unroll] for (int s = 0; s < 8; s++)
                {
                    float t = (s + 0.5) / 8;
                    float a = ang + s * 2.3999;                  // golden-angle spiral
                    float2 o = float2(cos(a), sin(a)) * t * r;
                    o.x *= _ScreenParams.y / _ScreenParams.x;
                    float e2;
                    float3 v = PosAt(i.uvd + o, e2) - P;
                    float d2 = dot(v, v);
                    float hor = dot(v, N) * rsqrt(d2 + 1e-4);
                    occ += saturate(hor - 0.12) * saturate(1 - d2 / (rad * rad * 4));
                }
                occ /= 8;
                float fade = saturate(1 - eye / 220);
                return half4(saturate(1 - occ * _AOParams.z * 1.6 * fade), eye / 1000, 0, 0);
            }
        ENDCG }
        // 7: depth-aware blur of the occlusion
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment f
            #pragma target 3.0
            half4 f (v2f i) : SV_Target
            {
                float e0 = tex2Dlod(_MainTex, float4(i.uv, 0, 0)).g * 1000;
                float acc = 0, wsum = 0;
                [unroll] for (int y = -2; y <= 2; y++)
                [unroll] for (int x = -2; x <= 2; x++)
                {
                    float2 o = float2(x, y) * _AOTexel.xy;
                    float2 t = tex2Dlod(_MainTex, float4(i.uv + o, 0, 0)).rg;
                    if (!(t.x == t.x)) t.x = 1;
                    float w = exp(-abs(t.y * 1000 - e0) / (e0 * 0.03 + 0.05)) * (1 - 0.12 * (abs(x) + abs(y)));
                    acc += t.x * w;
                    wsum += w;
                }
                return half4(acc / max(wsum, 1e-4), e0 / 1000, 0, 0);
            }
        ENDCG }
    }
}
