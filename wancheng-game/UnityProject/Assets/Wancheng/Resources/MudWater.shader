Shader "Wancheng/MudWater"
{
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 100
        ZWrite Off
        Cull Off
        Offset -1, -1
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            struct Varying
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };

            Varying Vert(appdata_base input)
            {
                Varying output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord;
                output.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                UNITY_TRANSFER_FOG(output, output.position);
                return output;
            }

            half4 Frag(Varying input) : SV_Target
            {
                float2 world = input.world.xz;
                float time = _Time.y;
                float ripple = sin(world.x * 17 + world.y * 13 + time * .71) *
                               sin(world.x * 13 - world.y * 22 - time * .49);
                float3 view = normalize(_WorldSpaceCameraPos - input.world);
                half reflected = pow(saturate(1.0 - view.y + ripple * .016), 4.1);
                half cloud = .85 + .13 * sin(world.x * .37 + world.y * .29) * cos(world.x * .19 - world.y * .23);
                half3 earth = half3(.088, .073, .054);
                half3 sky = half3(.43, .48, .48) * cloud + half3(.055, .043, .026) * ripple;
                half edge = 1.0 - smoothstep(.25, .50, length(input.uv - .5));
                half4 color = half4(lerp(earth, sky, reflected), edge * lerp(.44, .64, reflected));
                UNITY_APPLY_FOG(input.fogCoord, color);
                return color;
            }
            ENDCG
        }
    }
}
