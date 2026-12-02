Shader "Wancheng/ColdDawn"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            struct Varyings { float4 clip : SV_POSITION; float3 ray : TEXCOORD0; };
            Varyings Vert(appdata_base input)
            {
                Varyings o;
                o.clip = UnityObjectToClipPos(input.vertex);
                o.ray = input.vertex.xyz;
                return o;
            }

            float Rand(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }
            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Rand(i), Rand(i + float2(1,0)), f.x),
                            lerp(Rand(i + float2(0,1)), Rand(i + 1), f.x), f.y);
            }
            fixed4 Frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.ray);
                float h = saturate(d.y);
                float2 p = d.xz * 3.6 / (0.37 + h) + float2(31.3, 61.4);
                float fog = 0.53 * Noise(p) + 0.28 * Noise(p * 2.05) + 0.15 * Noise(p * 4.1);
                float3 zenith = float3(0.26, 0.34, 0.40);
                float3 horizon = float3(0.56, 0.64, 0.69);
                float3 cloud = lerp(float3(0.31, 0.38, 0.43), float3(0.68, 0.71, 0.70), smoothstep(0.28, 0.75, fog));
                float3 color = lerp(horizon, zenith, sqrt(h));
                color = lerp(color, cloud, 0.7 * smoothstep(0.02, 0.36, h));
                float light = pow(saturate(dot(d, normalize(float3(-0.49,0.20,0.84)))), 13.0);
                color += light * float3(0.18, 0.15, 0.10);
                return fixed4(color, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
