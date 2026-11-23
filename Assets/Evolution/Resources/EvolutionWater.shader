// Transparent water: deeper colour when looking straight down, shinier at grazing angles.
Shader "Evolution/Water"
{
    Properties
    {
        _Color ("Shallow", Color) = (0.16,0.42,0.48,0.55)
        _Deep ("Deep", Color) = (0.03,0.16,0.26,0.85)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard alpha:fade
        #pragma target 3.0
        struct Input { float3 viewDir; float3 worldPos; };
        fixed4 _Color, _Deep;
        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float facing = saturate(dot(normalize(IN.viewDir), float3(0,1,0)));
            float ripple = sin(IN.worldPos.x * 0.21 + _Time.y * 1.3) * cos(IN.worldPos.z * 0.17 + _Time.y * 0.9);
            fixed4 c = lerp(_Color, _Deep, facing * 0.7);
            o.Albedo = c.rgb + ripple * 0.015;
            o.Smoothness = 0.93;
            o.Metallic = 0.05;
            o.Alpha = lerp(0.95, c.a, facing);
        }
        ENDCG
    }
}
