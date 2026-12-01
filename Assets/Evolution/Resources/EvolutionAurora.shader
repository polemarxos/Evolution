// The northern lights: a tall, slowly rippling curtain, green at the foot fading to violet at the top, added to the
// night sky. _Intensity 0 hides it.
Shader "Evolution/Aurora"
{
    Properties { _Intensity ("Intensity", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Intensity;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata_base v)
            {
                v2f o;
                float4 p = v.vertex;
                // the curtain sways along its length
                p.z += sin(v.texcoord.x * 18.0 + _Time.y * 0.15) * 60.0 * v.texcoord.y + sin(v.texcoord.x * 7.0 - _Time.y * 0.07) * 90.0;
                o.pos = UnityObjectToClipPos(p);
                o.uv = v.texcoord.xy;
                return o;
            }
            half4 frag (v2f i) : SV_Target
            {
                float u = i.uv.x, h = i.uv.y;
                // vertical rays that drift, strongest low down, fading out at the top and the ends
                float rays = 0.55 + 0.45 * sin(u * 220.0 + _Time.y * 0.6) * sin(u * 37.0 - _Time.y * 0.2);
                float foot = saturate(h * 8.0) * pow(1.0 - h, 1.6);
                float ends = saturate(u * 6.0) * saturate((1.0 - u) * 6.0);
                float3 col = lerp(float3(0.15, 1.0, 0.45), float3(0.55, 0.25, 0.9), saturate(h * 1.4 - 0.2));
                return half4(col * rays * foot * ends * _Intensity, 1);
            }
            ENDCG
        }
    }
}
