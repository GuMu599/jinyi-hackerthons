Shader "Wancheng/WallArrowTrail"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "UnityCG.cginc"

            struct Attributes
            {
                float4 position : POSITION;
                fixed4 color : COLOR;
            };

            struct Interpolated
            {
                float4 position : SV_POSITION;
                fixed4 color : COLOR;
            };

            Interpolated Vertex(Attributes input)
            {
                Interpolated output;
                output.position = UnityObjectToClipPos(input.position);
                output.color = input.color;
                return output;
            }

            fixed4 Fragment(Interpolated input) : SV_Target
            {
                return input.color;
            }
            ENDCG
        }
    }
}
