// Sky dome: gradient from horizon to zenith with a sun glow. Drawn behind everything.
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
            #include "UnityCG.cginc"
            fixed4 _Zenith, _Horizon, _Ground, _SunColor;
            float4 _SunDir;
            float _Stars;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = normalize(v.vertex.xyz);
                return o;
            }
            float hash(float3 p) { return frac(sin(dot(p, float3(12.9898,78.233,45.164))) * 43758.5453); }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;
                fixed4 sky = h > 0 ? lerp(_Horizon, _Zenith, pow(saturate(h), 0.45)) : lerp(_Horizon, _Ground, saturate(-h * 4));
                float s = saturate(dot(d, normalize(_SunDir.xyz)));
                sky.rgb += _SunColor.rgb * (pow(s, 600) * 4 + pow(s, 12) * 0.25);
                if (_Stars > 0 && h > 0)
                {
                    float3 cell = floor(d * 220);
                    float st = step(0.9975, hash(cell));
                    sky.rgb += st * _Stars * (0.6 + 0.4 * hash(cell + 3));
                }
                return sky;
            }
            ENDCG
        }
    }
}
