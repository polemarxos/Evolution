// Shared weather for the game's shaders: wind, wet ground and land burned by wildfire (set by WorldView every frame).
#ifndef EVOLUTION_WEATHER
#define EVOLUTION_WEATHER
float4 _EvoScars[16];      // xy: centre (world x,z), z: radius (m), w: age 0 (fresh) .. 1 (grown back)
float _EvoScarCount;
float _EvoWind;            // 0 calm .. 1 storm
float4 _EvoWindDir;        // xz: direction the wind blows towards
float _EvoWet;             // 0 dry .. 1 soaked

// How burned the ground or plant at this point is (0..1), and how far it has grown back (0 fresh .. 1 healed).
float EvoScorch(float3 wp, out float age)
{
    float burned = 0; age = 1;
    for (int i = 0; i < 16; i++)
    {
        if (i >= (int)_EvoScarCount) break;
        float4 s = _EvoScars[i];
        float d = distance(wp.xz, s.xy);
        // ragged edge
        float edge = s.z * (0.85 + 0.15 * sin(wp.x * 0.13 + wp.z * 0.17 + i));
        float b = saturate((edge - d) / 6.0);
        if (b > burned) { burned = b; age = s.w; }
    }
    return burned;
}
#endif
