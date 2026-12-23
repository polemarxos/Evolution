// Clothes cut from the body: drawn from both sides (a skirt seen from below, a sleeve's inside), the normal turned to
// face whichever side is seen, so no shell ever shows its dark unlit back.
Shader "Evolution/Cloth"
{
    Properties
    {
        _Color ("Colour", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _Glossiness ("Smoothness", Range(0,1)) = 0.16
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex; fixed4 _Color; half _Glossiness;
        struct Input { float2 uv_MainTex; float facing : VFACE; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            o.Albedo = tex2D(_MainTex, IN.uv_MainTex).rgb * _Color.rgb;
            o.Normal = float3(0, 0, IN.facing > 0 ? 1 : -1);
            o.Smoothness = _Glossiness; o.Metallic = 0;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
