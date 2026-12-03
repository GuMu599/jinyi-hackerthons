Shader "Wancheng/CampAir"
{
    Properties
    {
        _Density ("Density", Range(0,1)) = 0.3
        _Seed ("Turbulence offset", Float) = 0
        _Plume ("Rising plume", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 100
        ZWrite Off
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            half _Density;
            float _Seed;
            half _Plume;

            struct Varying
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_FOG_COORDS(1)
            };

            Varying Vert(appdata_base input)
            {
                Varying output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord;
                UNITY_TRANSFER_FOG(output, output.position);
                return output;
            }

            float Hash(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * .1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1,0)), f.x),
                            lerp(Hash(cell + float2(0,1)), Hash(cell + 1.0), f.x), f.y);
            }

            half4 Frag(Varying input) : SV_Target
            {
                float2 uv = input.uv;
                float time = _Time.y;
                float x = uv.x - 0.5;
                float steer = uv.y * 0.14 + sin(uv.y * 4.4 + time * .46 + _Seed) * uv.y * 0.104;
                float width = 0.085 + uv.y * 0.31;
                float plume = 1.0 - smoothstep(width * .20, width, abs(x - steer));
                plume *= smoothstep(0.0, 0.12, uv.y) * (1.0 - smoothstep(0.42, 1.0, uv.y));
                float mist = (1.0 - smoothstep(.10, .50, abs(x))) *
                             smoothstep(0.0, 0.16, uv.y) * (1.0 - smoothstep(.21, .86, uv.y));
                float2 drift = float2(-time * 0.17 + _Seed, time * -lerp(.06, .39, _Plume));
                float2 p = uv * lerp(float2(10.0, 3.0), float2(7.0, 8.0), _Plume) + drift;
                half turbulence = Noise(p) * .58 + Noise(p * 2.17 + 2.6) * .28 + Noise(p * 4.07) * .14;
                half3 cool = half3(.55, .59, .60);
                half3 ash = lerp(half3(.19, .18, .16), half3(.46, .44, .40), uv.y);
                half4 color = half4(lerp(cool, ash, _Plume),
                                    lerp(mist, plume, _Plume) * smoothstep(.19, .85, turbulence) * _Density);
                UNITY_APPLY_FOG(input.fogCoord, color);
                return color;
            }
            ENDCG
        }
    }
}
