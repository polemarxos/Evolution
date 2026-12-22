// The island's ground. Vertex colour = weights for grass (r), forest floor (g), sand (b), dirt (a).
// Rock is added on steep slopes (projected from the side so cliffs do not smear) and snow on high peaks.
Shader "Evolution/Terrain"
{
    Properties
    {
        _Grass ("Grass", 2D) = "white" {}      _GrassN ("Grass N", 2D) = "bump" {}
        _Forest ("Forest floor", 2D) = "white" {} _ForestN ("Forest N", 2D) = "bump" {}
        _Sand ("Sand", 2D) = "white" {}        _SandN ("Sand N", 2D) = "bump" {}
        _Dirt ("Dirt", 2D) = "white" {}        _DirtN ("Dirt N", 2D) = "bump" {}
        _Rock ("Rock", 2D) = "white" {}        _RockN ("Rock N", 2D) = "bump" {}
        _Snow ("Snow", 2D) = "white" {}
        _Tile ("Tile size (m)", Float) = 5
        _SnowLine ("Snow line", Float) = 330
        _SeaLevel ("Sea level", Float) = 20
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.5
        #include "EvolutionWeather.cginc"
        sampler2D _Trample;
        float4 _TrampleScale;   // x: 1 / world size
        sampler2D _Grass, _GrassN, _Forest, _ForestN, _Sand, _SandN, _Dirt, _DirtN, _Rock, _RockN, _Snow;
        float _Tile, _SnowLine, _SeaLevel;
        float _EvoSnow, _EvoDry, _EvoBare, _EvoFrost, _EvoLitter, _EvoBloom, _EvoRainNow;

        struct Input { float3 worldPos; float4 color : COLOR; float3 wn; float2 scar; };

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.wn = UnityObjectToWorldNormal(v.normal);
            float sAge; o.scar.x = EvoScorch(mul(unity_ObjectToWorld, v.vertex).xyz, sAge); o.scar.y = sAge;
        }

        float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
        float vnoise(float2 p)
        {
            float2 i = floor(p), f = frac(p); float2 u = f * f * (3 - 2 * f);
            return lerp(lerp(hash(i), hash(i + float2(1,0)), u.x), lerp(hash(i + float2(0,1)), hash(i + float2(1,1)), u.x), u.y);
        }

        // Sample near and far tiling and blend, so repetition is not visible from the air.
        fixed4 Two(sampler2D s, float2 uv, float far) { return lerp(tex2D(s, uv), tex2D(s, uv * 0.23), far * 0.6); }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 wp = IN.worldPos;
            float2 uv = wp.xz / _Tile;
            float dist = distance(_WorldSpaceCameraPos, wp);
            float far = saturate((dist - 60) / 400);
            float4 w = IN.color;
            float macro = vnoise(wp.xz * 0.012) * 0.6 + vnoise(wp.xz * 0.05) * 0.4;
            w.r *= 0.7 + macro * 0.6;
            w.a += saturate(macro - 0.72) * 1.5 * (w.r + w.g);
            float sum = max(0.001, w.r + w.g + w.b + w.a);
            w /= sum;

            fixed3 grassCol = Two(_Grass, uv, far).rgb;
            float lumG = dot(grassCol, float3(0.3, 0.59, 0.11));
            grassCol = lerp(grassCol, fixed3(0.62, 0.55, 0.36) * (lumG * 1.8 + 0.15), saturate(_EvoDry * 0.8 + _EvoBare * 0.6) * (0.5 + macro * 0.5));
            fixed3 col = grassCol * w.r + Two(_Forest, uv, far).rgb * w.g + Two(_Sand, uv, far).rgb * w.b + Two(_Dirt, uv, far).rgb * w.a;
            float3 n = UnpackNormal(tex2D(_GrassN, uv)) * w.r + UnpackNormal(tex2D(_ForestN, uv)) * w.g + UnpackNormal(tex2D(_SandN, uv)) * w.b + UnpackNormal(tex2D(_DirtN, uv)) * w.a;

            // Rock on slopes: tri-planar so cliffs keep their texture.
            float3 wn = normalize(IN.wn);
            float slope = 1 - wn.y;
            float rockW = saturate((slope - 0.28 + (macro - 0.5) * 0.15) * 4.5);
            rockW = max(rockW, saturate((wp.y - 260) / 60) * 0.7);
            if (rockW > 0.001)
            {
                float3 bw = pow(abs(wn), 4); bw /= (bw.x + bw.y + bw.z);
                float rs = _Tile * 2.2;
                fixed3 rx = tex2D(_Rock, wp.zy / rs).rgb, ry = tex2D(_Rock, wp.xz / rs).rgb, rz = tex2D(_Rock, wp.xy / rs).rgb;
                fixed3 rock = rx * bw.x + ry * bw.y + rz * bw.z;
                col = lerp(col, rock, rockW);
                n = lerp(n, UnpackNormal(tex2D(_RockN, wp.xz / rs)), rockW);
            }
            // Snow on high, flat ground
            float snowW = saturate((wp.y - _SnowLine + (macro - 0.5) * 40) / 25) * saturate(wn.y * 2 - 0.6);
            float lowSnow = saturate(_EvoSnow * 1.3 - (1 - macro) * 0.35) * saturate(wn.y * 2.5 - 1.4) * saturate((wp.y - _SeaLevel - 0.5) / 2);
            snowW = max(snowW, lowSnow);
            col = lerp(col, tex2D(_Snow, uv).rgb * float3(0.8, 0.82, 0.86), snowW);     // fresh snow, not a white plate under bloom
            // Spring: a sprinkle of wildflowers in the meadows (white daisies, yellow buttercups, blue speedwell, red poppies)
            if (_EvoBloom > 0.01)
            {
                float2 fc = floor(wp.xz * 3.1);
                float fh = hash(fc), fh2 = hash(fc + 17.3);
                float2 fo = frac(wp.xz * 3.1) - 0.5 - (float2(fh, fh2) - 0.5) * 0.6;
                // fewer and only close by: a dot in every cell read as a regular grid of bright specks over the hills
                // (the 3D flowers of the ground cover carry the meadows further out)
                float near = saturate(1 - (dist - 12) / 18);
                float dot1 = saturate(1 - length(fo) * 6.5) * step(1 - _EvoBloom * 0.08 * (0.4 + macro), fh) * w.r * (1 - w.b) * (1 - w.b) * (1 - rockW) * (1 - snowW);
                float3 petal = fh2 < 0.35 ? float3(0.8, 0.8, 0.75) : fh2 < 0.65 ? float3(0.8, 0.68, 0.12) : fh2 < 0.85 ? float3(0.35, 0.45, 0.8) : float3(0.7, 0.1, 0.06);
                col = lerp(col, petal, saturate(dot1 * 3) * near);
            }
            // Autumn: fallen leaves lie on the forest floor and drift into the grass under the trees
            float litter = _EvoLitter * (w.g + w.r * 0.25) * (1 - rockW) * (1 - snowW) * (0.6 + macro * 0.6);
            float3 leaves = lerp(float3(0.55, 0.28, 0.08), float3(0.72, 0.5, 0.15), vnoise(wp.xz * 1.7)) * (0.7 + vnoise(wp.xz * 6.3) * 0.5);
            col = lerp(col, leaves, saturate(litter) * 0.75);
            // Paths worn by feet: bare packed earth where people walk often.
            float tr = tex2D(_Trample, wp.xz * _TrampleScale.x).r;
            float path = saturate((tr - 0.06 + (vnoise(wp.xz * 0.9) - 0.5) * 0.05) * 9.0) * (1 - rockW) * (1 - snowW);
            col = lerp(col, Two(_Dirt, uv, far).rgb * 0.82, path * 0.85);
            n = lerp(n, float3(0, 0, 1), path * 0.5);
            // Wildfire: black ash, then the first green comes back and the scar fades over the years.
            float sAge = IN.scar.y; float burnt = saturate(IN.scar.x * 1.3 - (vnoise(wp.xz * 0.2) - 0.5) * 0.4) * (1 - snowW);
            float3 ash = lerp(float3(0.11, 0.095, 0.08), float3(0.2, 0.18, 0.15), vnoise(wp.xz * 0.7) * 0.6 + vnoise(wp.xz * 3.1) * 0.4);
            float3 regrow = lerp(ash, col, saturate(sAge * 1.6 - 0.15));
            col = lerp(col, lerp(ash, regrow, saturate(sAge * 3)), burnt);
            // Hoar frost on still, cold mornings: white on the grass and the flat ground until the sun melts it
            float frost = _EvoFrost * saturate(wn.y * 1.5 - 0.3) * (1 - w.b) * (1 - snowW) * (0.75 + vnoise(wp.xz * 2.3) * 0.25);
            col = lerp(col, float3(0.84, 0.87, 0.91) * (0.85 + vnoise(wp.xz * 9.0) * 0.2), frost * 0.7);
            // Wet sand near the waterline
            float wet = saturate(1 - (wp.y - _SeaLevel) / 1.5) * w.b;
            col *= 1 - wet * 0.35;
            // The swash: each wave runs up the sand as a thin sheet of water and slides back, leaving a lace of foam
            // at its edge and the sand it covered dark and shining.
            float swT = _Time.y * 0.52 + vnoise(wp.xz * 0.025) * 6.0;
            float swash = 0.08 + 0.3 * pow(saturate(sin(swT) * 0.5 + 0.5), 1.6);
            float shoreSand = w.b * saturate((wp.y - _SeaLevel + 0.15) * 6.0) * (1 - snowW);
            float film = saturate((_SeaLevel + swash - wp.y) * 9.0) * shoreSand;
            float lace = exp(-abs(wp.y - (_SeaLevel + swash)) * 110.0) * saturate(vnoise(wp.xz * 3.3 + _Time.y * 0.1) * vnoise(wp.xz * 0.9 - 3.1) * 4.0 - 0.55) * shoreSand;
            col = lerp(col, col * 0.55 + float3(0.02, 0.04, 0.05), film * 0.7);
            col = lerp(col, float3(0.86, 0.89, 0.9), saturate(lace) * 0.85);
            wet = max(wet, film * 1.6);
            // Rain soaks the ground: darker and glossy; water stands in puddles on flat, low spots.
            float soak = _EvoWet * (1 - snowW);
            col *= 1 - soak * 0.32;
            float puddle = saturate((vnoise(wp.xz * 0.11) * 0.6 + vnoise(wp.xz * 0.43) * 0.4 - 1.05 + soak * 0.55) * 8.0) * saturate((wn.y - 0.978) * 70.0) * (1 - w.b);
            // muddy pools on paths, only where the path is nearly level (water runs off a slope)
            float mud = path * saturate(soak * 2 - 0.8) * saturate((vnoise(wp.xz * 0.35) - 0.45) * 6) * saturate((wn.y - 0.975) * 60.0);
            col = lerp(col, col * 0.35 + float3(0.02, 0.025, 0.03), puddle);
            col = lerp(col, col * 0.55 + float3(0.05, 0.035, 0.02), mud);      // brown, not black
            puddle = max(puddle, mud * 0.75);
            n = lerp(n, float3(0, 0, 1), puddle);
            // raindrops falling into the puddles: rings spreading from scattered points, each starting at its own moment
            if (_EvoRainNow > 0.01 && puddle > 0.01)
            {
                float2 rp = wp.xz * 2.2;
                float2 rc = floor(rp);
                float2 rf = frac(rp) - 0.5 + (float2(hash(rc), hash(rc + 7.1)) - 0.5) * 0.6;
                float ph = frac(_Time.y * 1.4 + hash(rc + 3.3));
                float rr = length(rf);
                float front = ph * 0.45;
                float ring = sin((rr - front) * 70.0) * saturate(1.0 - abs(rr - front) * 14.0) * (1.0 - ph) * step(hash(rc + 11.0), _EvoRainNow);
                n.xy += (rf / max(rr, 1e-3)) * ring * 0.35 * puddle;
            }
            // a hard frost: the puddles freeze over, pale and dull, with feathery frost patterns on the ice
            float puddleIce = saturate((_EvoFrost - 0.25) * 3.0) * puddle;
            if (puddleIce > 0.01)
            {
                float fern = vnoise(wp.xz * 6.0) * 0.5 + vnoise(wp.xz * 17.0 + 3.1) * 0.3 + vnoise(wp.xz * 41.0) * 0.2;
                float feathers = saturate((abs(fern - 0.5) < 0.06 ? 1.0 : 0.0) + saturate((fern - 0.62) * 4.0));
                float3 iceCol = lerp(float3(0.42, 0.47, 0.52), float3(0.78, 0.82, 0.86), feathers);
                col = lerp(col, iceCol, puddleIce);
                puddle *= 1.0 - puddleIce * feathers * 0.7;      // frosted feathers are matte, the clear ice between them shines
            }
            wet = max(wet, soak * 0.6);

            o.Albedo = col;
            o.Normal = normalize(lerp(float3(0,0,1), n, 0.85));
            o.Smoothness = saturate(0.05 * (1 - snowW) + wet * 0.45 * (1 - snowW) + puddle * 0.9) * (1 - burnt * 0.9);   // ash is matte
            o.Metallic = 0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
