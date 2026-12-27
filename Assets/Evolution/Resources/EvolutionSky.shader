// Sky dome: atmosphere gradient, sun disc and glow, moving clouds lit by the sun, and stars at night.
Shader "Evolution/Sky"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (0.25,0.45,0.8,1)
        _Horizon ("Horizon", Color) = (0.75,0.85,0.95,1)
        _Ground ("Ground", Color) = (0.35,0.35,0.33,1)
        _SunDir ("Sun Direction", Vector) = (0,1,0,0)
        _SunColor ("Sun Color", Color) = (1,0.95,0.8,1)
        _Stars ("Stars", Range(0,1)) = 0
        _Cloud ("Cloud cover", Range(0,1)) = 0.35
        _CloudDark ("Cloud darkness", Range(0,1)) = 0
        _CloudLight ("Cloud light", Color) = (1,1,1,1)
        _Ash ("Ash", Range(0,1)) = 0
        _MoonDir ("Moon direction", Vector) = (0,-1,0,0)
        _MoonPhase ("Moon phase 0 new .. 0.5 full .. 1 new", Range(0,1)) = 0.5
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Front ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            fixed4 _Zenith, _Horizon, _Ground, _SunColor, _CloudLight;
            float4 _SunDir, _MoonDir;
            float _MoonPhase;
            float _Stars, _Cloud, _CloudDark, _Ash, _EvoRainbow, _EvoSats, _EvoStation, _EvoRing, _EvoDyson, _EvoCityGlow, _EvoSpace, _EvoStarsDim;
            float _EvoEclipse, _EvoBlood, _EvoMeteors; float4 _EvoComet;
            float _EvoFlares, _EvoMoonBase, _EvoMiners, _EvoMars, _EvoMirrors, _EvoMoon2;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = normalize(v.vertex.xyz);
                return o;
            }
            float hash(float3 p) { return frac(sin(dot(p, float3(12.9898,78.233,45.164))) * 43758.5453); }
            float hash2(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float vnoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash2(i), hash2(i + float2(1,0)), f.x), lerp(hash2(i + float2(0,1)), hash2(i + float2(1,1)), f.x), f.y);
            }
            float fbm(float2 p)
            {
                float s = 0, a = 0.5;
                [unroll] for (int i = 0; i < 6; i++) { s += a * vnoise(p); p = p * 2.03 + float2(17.1, 9.3); a *= 0.5; }
                return s;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;
                float3 L = normalize(_SunDir.xyz);
                // In space: a black sky full of steady stars, and the bare white sun.
                if (_EvoSpace > 0.5)
                {
                    float3 cellS = floor(d * 300);
                    float stS = step(0.996, hash(cellS)) * (0.4 + 0.6 * hash(cellS + 3));
                    float3 bandNS = normalize(float3(0.3, 0.5, 0.8));
                    float bandS = exp(-pow(dot(d, bandNS) * 4, 2));
                    float sS = saturate(dot(d, L));
                    float3 space = stS * 1.4 + bandS * 0.06 * fbm(d.xz * 18) * float3(0.85, 0.88, 1) + step(0.99985, sS) * 40 + pow(sS, 2000) * 2;
                    return fixed4(space, 1);
                }
                fixed3 sky = h > 0 ? lerp(_Horizon.rgb, _Zenith.rgb, pow(saturate(h), 0.45)).rgb : lerp(_Horizon.rgb, _Ground.rgb, saturate(-h * 4));
                float s = saturate(dot(d, L));
                // Mie glow around the sun and the sun disc itself.
                sky += _SunColor.rgb * (pow(s, 8) * 0.18 + pow(s, 64) * 0.35);
                float disc = smoothstep(0.9994, 0.9997, s);
                if (_Stars > 0 && h > 0)
                {
                    // the sky turns through the night
                    float ang = _Time.y * 0.0;
                    float3 cell = floor(d * 260);
                    // over a big city only the brightest stars show, and the milky way is gone
                    float dimS = saturate(_EvoStarsDim);
                    float st = step(0.9978 + dimS * 0.0019, hash(cell));
                    float tw = 0.7 + 0.3 * sin(_Time.y * 3 + hash(cell + 7) * 40);
                    // stars of different colours: blue-white, white, yellow, the odd orange giant
                    float sc = hash(cell + 11);
                    float3 starCol = sc < 0.2 ? float3(0.75, 0.85, 1.15) : sc < 0.75 ? float3(1, 1, 1) : sc < 0.93 ? float3(1.1, 1.0, 0.8) : float3(1.2, 0.8, 0.55);
                    sky += st * _Stars * (0.5 + 0.5 * hash(cell + 3)) * tw * starCol;
                    // the evening and morning star: Venus, bright and steady, low beside where the sun has gone
                    float3 V = normalize(float3(-_SunDir.x * 0.2 + 0.35, 0.12, -_SunDir.z * 0.2) + normalize(float3(_SunDir.x, 0, _SunDir.z)) * 0.8);
                    if (_SunDir.y < 0.02 && _SunDir.y > -0.35) sky += float3(1.1, 1.05, 0.95) * smoothstep(0.999985, 0.999998, dot(d, normalize(float3(V.x, 0.1 + saturate(-_SunDir.y) * 0.5, V.z)))) * _Stars * 3.5;
                    // Milky way band
                    float3 bandN = normalize(float3(0.3, 0.5, 0.8));
                    float bd = dot(d, bandN);
                    float band = exp(-pow(bd * 4, 2));
                    float core = exp(-pow(bd * 9, 2));
                    float clouds = fbm(d.xz * 18) * 0.7 + fbm(d.xz * 47 + 3) * 0.3;
                    float dust = smoothstep(0.45, 0.75, fbm(d.xz * 30 + 11)) * core;          // dark dust lanes along the middle
                    sky += (band * 0.09 + core * 0.06) * _Stars * clouds * (1 - dust * 0.8) * float3(0.82, 0.86, 1) * (1 - dimS);
                    // many more faint stars inside the band
                    float st2 = step(0.985, hash(floor(d * 520))) * band;
                    sky += st2 * _Stars * 0.25 * (1 - dimS);
                }

                // Clouds on a curved layer above the island.
                float cloudA = 0;
                fixed3 cloudCol = 0;
                if (h > 0.0)
                {
                    float2 uv = d.xz / (h + 0.12) * 1.4 + _Time.y * float2(0.004, 0.0025);
                    float n = fbm(uv);
                    float n2 = fbm(uv * 2.6 + 4.1);
                    float cover = lerp(0.72, 0.3, _Cloud);
                    cloudA = smoothstep(cover, cover + 0.22, n * 0.75 + n2 * 0.35);
                    // light from the sun side, darker cores
                    float shade = saturate(1 - (n - cover) * 2.2);
                    float silver = pow(s, 6) * 0.8;
                    fixed3 lit = _CloudLight.rgb * (0.55 + 0.45 * shade) + _SunColor.rgb * silver;
                    cloudCol = lerp(lit, lit * 0.35, _CloudDark);
                    // high thin cirrus streaks in fair weather, drawn out by the upper wind
                    float2 cu = d.xz / (h + 0.05) * float2(0.35, 2.2) + _Time.y * float2(0.006, 0.0);
                    float ci = smoothstep(0.55, 0.85, fbm(cu) * 0.8 + fbm(cu * 3.1 + 1.7) * 0.3) * 0.38 * (1 - _Cloud) * (1 - _CloudDark);
                    cloudCol = lerp(cloudCol, _CloudLight.rgb * 1.05 + _SunColor.rgb * silver * 0.6, saturate(ci * (1 - cloudA) * 2));
                    cloudA = max(cloudA, ci);
                    cloudA *= saturate(h * 8);           // fade towards the horizon
                    cloudA = saturate(cloudA + _Cloud * _CloudDark * 0.8 * saturate(h * 5));
                }
                // A rainbow after rain: the bow sits 42 degrees from the point opposite the sun, red outside, violet inside.
                if (_EvoRainbow > 0.001 && L.y > -0.05)
                {
                    float ang = degrees(acos(saturate(dot(d, -L))));
                    float t01 = saturate((ang - 40.0) / 2.6);
                    float band = saturate(1 - abs(ang - 41.3) / 1.6);
                    float3 bow = saturate(float3(abs(t01 * 6 - 3) - 1, 2 - abs(t01 * 6 - 2), 2 - abs(t01 * 6 - 4)));
                    float2 secondary = float2(saturate(1 - abs(ang - 51.5) / 1.2), 0);
                    sky += (bow * band + bow.bgr * secondary.x * 0.35) * _EvoRainbow * 0.38 * saturate(h * 8 + 0.2);
                }
                // The moon: a disc lit from the sun's side, so it waxes and wanes over a month.
                float3 M = normalize(_MoonDir.xyz);
                float mc = dot(d, M);
                if (mc > 0.998 && M.y > -0.05)
                {
                    float3 right = normalize(cross(M, float3(0, 1, 0)) + float3(0.0001, 0, 0));
                    float3 up = cross(right, M);
                    float lowM = saturate(1 - M.y / 0.22);      // near the horizon the moon looks bigger and turns gold to orange
                float2 q = float2(dot(d, right), dot(d, up)) / (0.0548 * (1 + lowM * 0.18));         // -1..1 across the disc
                    float r2 = dot(q, q);
                    if (r2 < 1)
                    {
                        float z = sqrt(1 - r2);
                        float ph = _MoonPhase * 6.2831853;
                        float3 lightDir = float3(sin(ph), 0, -cos(ph));         // where the sun lights the moon from
                        float lit = saturate(dot(float3(q, z), lightDir) * 4 + 0.05);
                        float maria = 0.75 + 0.25 * vnoise(q * 3.1 + 2.0) * vnoise(q * 7.3);
                        float3 moon = lerp(float3(0.95, 0.93, 0.88), float3(1.05, 0.68, 0.36), lowM * 0.85) * lit * maria * 1.6 * smoothstep(1, 0.92, r2);
                        // a lunar eclipse: the earth's shadow turns the full moon a dim copper red
                        moon = lerp(moon, float3(0.42, 0.11, 0.05) * maria * smoothstep(1, 0.92, r2) * 1.2, _EvoBlood);
                        float disc = smoothstep(1, 0.95, r2) * (1 - _Ash);
                        // the dark side hides the stars at night but is lost in the blue by day
                        sky *= 1 - disc * (1 - saturate(lit * 1.5)) * _Stars * 0.85;
                        sky = lerp(sky, max(sky, moon), disc * saturate(lit * 2));
                        // the moon base: a scatter of lights on the night side of the moon
                        if (_EvoMoonBase > 0.5)
                        {
                            float lights = step(0.82, vnoise(q * 17.0 + 3.1)) * step(0.6, vnoise(q * 41.0)) * smoothstep(1, 0.8, r2);
                            sky += float3(1.0, 0.85, 0.55) * lights * saturate(1 - lit * 3) * 0.9 * _Stars;
                        }
                    }
                }
                sky += float3(0.6, 0.65, 0.8) * pow(saturate(mc), 900) * 0.25 * (1 - abs(_MoonPhase * 2 - 1)) * _Stars;   // soft halo
                // A comet: a bright head and a long faint tail fanning out, pointing away from where the sun went down.
                if (_EvoComet.w > 0.001 && h > 0)
                {
                    float3 C = normalize(_EvoComet.xyz);
                    float3 cr = normalize(cross(C, float3(0, 1, 0)) + float3(0.0001, 0, 0)), cu = cross(cr, C);
                    float2 q = float2(dot(d, cr), dot(d, cu)) / 0.22;            // the tail is about 12 degrees long
                    float2 td = normalize(float2(-L.x * cr.x - L.z * cr.z + 0.3, 0.8));
                    float along = dot(q, td), perp = abs(q.x * td.y - q.y * td.x);
                    float head = exp(-dot(q, q) * 900.0) * 3.0;
                    float tail = step(0, along) * saturate(1 - along) * exp(-perp * perp / (0.0025 + along * along * 0.05)) * (0.6 + 0.4 * vnoise(float2(along * 30.0, perp * 60.0)));
                    sky += float3(0.75, 0.85, 1.0) * (head + tail * 0.35) * _EvoComet.w * _Stars * (1 - _Cloud * 0.8);
                }
                // Shooting stars: now and then a short streak drawn across the dark sky.
                if (_EvoMeteors > 0 && _Stars > 0.05 && h > 0.05)
                {
                    float slot = floor(_Time.y / 2.5);
                    float3 hs = float3(slot, slot * 1.7 + 3.1, slot * 0.37 + 9.2);
                    if (hash(hs) < _EvoMeteors)
                    {
                        float tt = frac(_Time.y / 2.5) / 0.35;      // the streak lasts a third of a second of each slot
                        if (tt < 1)
                        {
                            float az = hash(hs + 1) * 6.2831853, el = 0.35 + hash(hs + 2) * 0.8;
                            float3 A = float3(cos(az) * cos(el), sin(el), sin(az) * cos(el));
                            float3 B = normalize(cross(A, float3(hash(hs + 3) - 0.5, -0.6, hash(hs + 4) - 0.5)));
                            float3 head = normalize(A + B * tt * 0.12), tailP = normalize(A + B * max(0, tt - 0.35) * 0.12);
                            float3 seg = head - tailP; float sl = max(1e-5, dot(seg, seg));
                            float k = saturate(dot(d - tailP, seg) / sl);
                            float dist = length(d - (tailP + seg * k));
                            sky += float3(0.9, 0.95, 1.0) * exp(-dist * dist * 4e6) * (0.3 + 0.7 * k) * _Stars * (1 - tt * 0.6) * 2.0 * (1 - _Cloud);
                        }
                    }
                }
                // Satellites: tiny points crossing the night sky on their orbits (a full pass takes a few minutes).
                if (_EvoSats > 0.5 && _Stars > 0.05 && h > 0.05)
                {
                    [loop] for (int k = 0; k < 40; k++)
                    {
                        if (k >= _EvoSats) break;
                        float3 ax = normalize(float3(hash(float3(k, 1, 2)) - 0.5, hash(float3(k, 3, 4)) * 0.6 + 0.2, hash(float3(k, 5, 6)) - 0.5));
                        float3 b1 = normalize(cross(ax, float3(0.3, 0.2, 1)));
                        float3 b2 = cross(ax, b1);
                        float a = _Time.y * (0.004 + hash(float3(k, 7, 8)) * 0.006) + hash(float3(k, 9, 1)) * 6.283;
                        float3 sp = b1 * cos(a) + b2 * sin(a);
                        sky += smoothstep(0.999996, 0.999999, dot(d, sp)) * _Stars * 1.2 * (0.4 + hash(float3(k, 2, 9)));
                    }
                }
                // The space station: the brightest moving light, crossing every few minutes.
                if (_EvoStation > 0.5 && h > 0.02)
                {
                    float a = _Time.y * 0.011;
                    float3 sp = normalize(float3(cos(a), 0.55 + 0.35 * sin(a * 0.5), sin(a)));
                    sky += smoothstep(0.999992, 0.999998, dot(d, sp)) * (3 * _Stars + 0.25) * float3(1, 0.97, 0.9);
                }
                // Satellite flares: now and then a satellite's panels catch the sun and it brightens for a few seconds.
                if (_EvoFlares > 0.5 && _Stars > 0.05 && h > 0.05)
                {
                    [loop] for (int k = 0; k < 3; k++)
                    {
                        float3 ax = normalize(float3(hash(float3(k, 11, 2)) - 0.5, hash(float3(k, 13, 4)) * 0.5 + 0.3, hash(float3(k, 15, 6)) - 0.5));
                        float3 b1 = normalize(cross(ax, float3(0.3, 0.2, 1))); float3 b2 = cross(ax, b1);
                        float a = _Time.y * 0.006 + k * 2.1;
                        float3 sp = b1 * cos(a) + b2 * sin(a);
                        float fl = exp(-pow(frac(_Time.y * 0.013 + k * 0.37) - 0.5, 2) * 900);
                        sky += smoothstep(0.999993, 0.999999, dot(d, sp)) * _Stars * (0.4 + fl * 12);
                    }
                }
                // Asteroid miners: faint orange lights drifting along the ecliptic, the ore haulers coming home.
                if (_EvoMiners > 0.5 && _Stars > 0.05 && h > 0.0)
                {
                    [loop] for (int k = 0; k < 6; k++)
                    {
                        float a = _Time.y * (0.0015 + k * 0.0004) + k * 1.05;
                        float3 sp = normalize(float3(cos(a), 0.25 + 0.12 * sin(k * 2.3), sin(a)));
                        sky += smoothstep(0.999994, 0.999999, dot(d, sp)) * _Stars * float3(1, 0.6, 0.3) * 1.5;
                    }
                }
                // Mars: a steady red point, turning blue-green as it is terraformed; a soft glow round it once it has air.
                if (_EvoMars > 0.001 && h > 0.0)
                {
                    float3 mp = normalize(float3(0.55, 0.42, -0.72));
                    float3 mcol = lerp(float3(1.0, 0.45, 0.25), float3(0.45, 0.8, 1.0), saturate(_EvoMars - 1));
                    float md = dot(d, mp);
                    sky += mcol * (smoothstep(0.999985, 0.999998, md) * 3 + pow(saturate(md), 40000) * 0.4 * saturate(_EvoMars - 1)) * _Stars;
                }
                // Orbital mirrors: a few fixed bright points high in the south that light the night.
                if (_EvoMirrors > 0.5 && h > 0.1)
                {
                    [loop] for (int k = 0; k < 5; k++)
                    {
                        float3 sp = normalize(float3(-0.4 + k * 0.2, 0.62 + 0.05 * sin(k * 1.7), 0.7));
                        float md = dot(d, sp);
                        sky += float3(1, 0.97, 0.9) * (smoothstep(0.999993, 0.999999, md) * 4 + pow(saturate(md), 60000) * 0.08) * saturate(_Stars * 2 + 0.1);
                    }
                }
                // A second moon: a small captured asteroid, grey-brown and lit from the sun's side, crossing the sky every night.
                if (_EvoMoon2 > 0.5)
                {
                    float a = _Time.y * 0.004 + 1.3;
                    float3 M2 = normalize(float3(cos(a), 0.3 + 0.22 * sin(a * 0.7), sin(a)));
                    float c2 = dot(d, M2);
                    if (c2 > 0.99994 && M2.y > -0.05)
                    {
                        float3 r2v = normalize(cross(M2, float3(0, 1, 0)) + 0.0001); float3 u2 = cross(r2v, M2);
                        float2 q2 = float2(dot(d, r2v), dot(d, u2)) / 0.011;
                        float rr = dot(q2, q2) * (1 + 0.3 * vnoise(q2 * 2 + 5));
                        if (rr < 1)
                        {
                            float z2 = sqrt(saturate(1 - rr));
                            float3 nrm = q2.x * r2v + q2.y * u2 - z2 * M2;      // the face turned to us
                            float lit2 = saturate(dot(nrm, L) * 1.2 + 0.08);
                            float3 col2 = float3(0.62, 0.55, 0.48) * (0.7 + 0.3 * vnoise(q2 * 6)) * lit2 * 1.4;
                            sky = lerp(sky, col2 + sky * 0.2, smoothstep(1, 0.85, rr));
                        }
                    }
                }
                // The orbital ring: a thin bright arc across the whole sky, lit cities along it at night.
                if (_EvoRing > 0.5 && h > -0.02)
                {
                    float3 N = normalize(float3(0.15, 0.42, 1));
                    float off = dot(d, N) - 0.18;
                    float band = exp(-off * off / 0.000012) + 0.35 * exp(-(off - 0.006) * (off - 0.006) / 0.000004);
                    float lights = step(0.6, hash(floor(d * 900))) * _Stars;
                    sky = lerp(sky, float3(0.85, 0.87, 0.9) * (0.35 + 0.65 * (1 - _Stars)) + float3(1, 0.85, 0.6) * lights * 1.5, saturate(band) * 0.85 * saturate(h * 30 + 0.6));
                }
                // city light: a warm glow low in the sky and lighting the cloud bases from below; it hides faint stars
                if (_EvoCityGlow > 0.01)
                {
                    float low = exp(-max(h, 0) * 9);
                    sky += float3(0.16, 0.1, 0.05) * low * _EvoCityGlow;
                    cloudCol += float3(0.12, 0.08, 0.05) * _EvoCityGlow;
                }
                sky = lerp(sky, cloudCol, cloudA);
                // A Dyson swarm: the sun's disc is a shimmering lattice of collectors, dimmer and stranger.
                if (_EvoDyson > 0.5)
                {
                    float3 ru = normalize(cross(L, float3(0, 1, 0)) + float3(0.0001, 0, 0)); float3 uu = cross(ru, L);
                    float2 q = float2(dot(d, ru), dot(d, uu)) / 0.0045;
                    float lattice = 0.45 + 0.55 * step(0.35, frac(q.x * 3 + _Time.y * 0.02)) * step(0.35, frac(q.y * 3 - _Time.y * 0.015));
                    disc *= lattice;
                    sky += _SunColor.rgb * pow(s, 400) * 0.6 * (0.5 + 0.5 * sin(_Time.y * 0.7 + q.x * 2));
                }
                sky += _SunColor.rgb * disc * 20 * (1 - cloudA);
                sky = lerp(sky, float3(0.32, 0.27, 0.22) * (_SunColor.rgb + 0.15), _Ash * 0.8);
                // A solar eclipse: the sky darkens towards dusk, the moon's black disc over the sun, the white corona round it.
                if (_EvoEclipse > 0.001)
                {
                    float sd = dot(d, L);
                    sky *= 1 - _EvoEclipse * 0.82;
                    float covered = smoothstep(0.99925, 0.99945, sd) * saturate(_EvoEclipse * 1.4);
                    float corona = pow(saturate(sd), 1800) * saturate((_EvoEclipse - 0.85) * 7);
                    sky = lerp(sky, float3(0.01, 0.01, 0.015), covered) + float3(0.9, 0.93, 1.0) * corona * (1 - covered) * 1.5;
                }
                return fixed4(sky, 1);
            }
            ENDCG
        }
    }
}
