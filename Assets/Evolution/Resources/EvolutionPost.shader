// The camera's finishing pass: height fog with sunlit haze, light shafts through trees and clouds,
// bloom on bright fire and sky, filmic (ACES) tone mapping, colour grading, vignette and fine film grain.
Shader "Hidden/Evolution/Post"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Bloom, _Shafts;
    float4 _MainTex_TexelSize;
    UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
    float4 _Threshold;           // x threshold, y knee, z clamp
    float _SampleScale;
    float4 _SunScreen;           // xy sun position on screen, z visible (0-1)
    float4 _SunColor, _FogColor;
    float4 _FogParams;           // x density, y falloff, z base height, w sun scatter
    float4 _Grade;               // x exposure, y contrast, z saturation, w warmth
    float4 _Extras;              // x bloom, y vignette, z grain, w shafts
    float4 _CornerBL, _CornerBR, _CornerTL, _CornerTR;
    float4 _CamPos, _SunDir;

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
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        // 0: bloom prefilter
        Pass { CGPROGRAM
            #pragma vertex vert
            #pragma fragment f
            half4 f (v2f i) : SV_Target { return half4(Prefilter(Box(i.uv, 1)), 1); }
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
                half3 c = tex2D(_MainTex, i.uv).rgb;

                // Height fog: thicker in valleys and over water, glowing towards the sun.
                float raw = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.uvd);
                float eye = LinearEyeDepth(raw);
                float far01 = Linear01Depth(raw);
                float3 ray = lerp(lerp(_CornerBL.xyz, _CornerBR.xyz, i.uvd.x), lerp(_CornerTL.xyz, _CornerTR.xyz, i.uvd.x), i.uvd.y);
                float3 dir = normalize(ray);
                float dist = length(ray * eye);
                float dy = ray.y * eye;
                float k = _FogParams.y;
                float camH = _CamPos.y - _FogParams.z;
                float integ = _FogParams.x * exp(-k * camH) * dist * (abs(k * dy) > 0.001 ? (1 - exp(-k * dy)) / (k * dy) : 1);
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
                c = saturate((c - 0.5) * _Grade.y + 0.5);

                float2 d = i.uv - 0.5;
                c *= 1 - dot(d, d) * _Extras.y;
                c += (hash(i.uv * _ScreenParams.xy + frac(_Time.y * 7.3)) - 0.5) * _Extras.z;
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
    }
}
