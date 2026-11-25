// Shared weather for the game's shaders: wind, wet ground and land burned by wildfire (set by WorldView every frame).
#ifndef EVOLUTION_WEATHER
#define EVOLUTION_WEATHER
sampler2D _EvoScarTex;     // whole island: r = how burned (0-1), g = how far grown back (0 fresh .. 1 healed)
float4 _EvoScarScale;      // x: 1 / island size
float _EvoWind;            // 0 calm .. 1 storm
float4 _EvoWindDir;        // xz: direction the wind blows towards
float _EvoWet;             // 0 dry .. 1 soaked

// How burned the ground or plant at this point is (0..1), and how far it has grown back (0 fresh .. 1 healed).
float EvoScorch(float3 wp, out float age)
{
    float4 t = tex2Dlod(_EvoScarTex, float4(wp.xz * _EvoScarScale.x, 0, 0));
    age = t.g;
    // ragged edge
    float wob = 0.15 * sin(wp.x * 0.13 + wp.z * 0.17) + 0.1 * sin(wp.x * 0.41 - wp.z * 0.37);
    return saturate((t.r - 0.35 + wob) * 3.0);
}
#endif
