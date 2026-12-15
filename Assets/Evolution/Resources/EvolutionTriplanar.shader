// Buildings, boats and anything modelled in code: photo textures projected from three sides in world space,
// so no UVs are needed. The normal map adds crevice shading; snow settles on upward faces.
Shader "Evolution/Triplanar"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Scale ("Metres per tile", Float) = 2
        _Glossiness ("Smoothness", Range(0,1)) = 0.1
        _SpecColor ("Specular colour", Color) = (0.12,0.12,0.12,1)
        _Cavity ("Crevice shading", Range(0,2)) = 0.8
        _Emission ("Glow", Color) = (0,0,0,0)
        _Desat ("Grey out the photo", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 300
        CGPROGRAM
        #pragma surface surf BlinnPhong fullforwardshadows addshadow
        #pragma multi_compile_instancing
        #pragma target 3.0
        sampler2D _MainTex, _BumpMap;
        half _Glossiness, _Scale, _Cavity, _Desat;
        // a plain uniform, not an instanced property: instanced _Color drew retinted copies black under Mesa
        fixed4 _Color;
        fixed4 _Emission;
        float _EvoSnow;
        fixed4 _EvoAmbSky, _EvoAmbGround;
        struct Input { float3 worldPos; float3 worldNormal; };

        void surf (Input IN, inout SurfaceOutput o)
        {
            float3 n = normalize(IN.worldNormal);
            float3 w = pow(abs(n), 4); w /= (w.x + w.y + w.z);
            float3 p = IN.worldPos / _Scale;
            fixed4 cx = tex2D(_MainTex, p.zy), cy = tex2D(_MainTex, p.xz), cz = tex2D(_MainTex, p.xy);
            fixed3 c = cx.rgb * w.x + cy.rgb * w.y + cz.rgb * w.z;
            float3 nx = UnpackNormal(tex2D(_BumpMap, p.zy)), ny = UnpackNormal(tex2D(_BumpMap, p.xz)), nz = UnpackNormal(tex2D(_BumpMap, p.xy));
            float flat = nx.z * w.x + ny.z * w.y + nz.z * w.z;          // 1 on flat parts, lower in cracks and grooves
            c *= lerp(1, saturate(flat * flat), _Cavity);
            c = lerp(c, dot(c, fixed3(0.3, 0.59, 0.11)).xxx, _Desat);
            c *= _Color.rgb;
            float snow = _EvoSnow * saturate(n.y * 2.2 - 0.9);
            o.Albedo = lerp(c, fixed3(0.66, 0.68, 0.72), snow);      // as bright as the snow on the ground (it glowed under bloom at 0.8 with the sky light added)
            o.Specular = 0.1 + lerp(_Glossiness, 0.35, snow) * 0.5;
            o.Gloss = lerp(_Glossiness, 0.35, snow) * 0.5;
            // sky and ground light in the shade (Unity's own ambient light can be missing without baked lighting)
            o.Emission = _Emission.rgb + o.Albedo * lerp(_EvoAmbGround.rgb, _EvoAmbSky.rgb, saturate(n.y * 0.5 + 0.5)) * 0.55;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
