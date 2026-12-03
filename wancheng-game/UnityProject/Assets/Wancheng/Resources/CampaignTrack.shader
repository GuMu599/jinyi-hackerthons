Shader "Wancheng/CampaignTrack"
{
    Properties { _MainTex ("Mud grain", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent-28" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Offset -1, -1
        ZWrite Off
        CGPROGRAM
        #pragma surface Paint Lambert alpha:fade noforwardadd
        sampler2D _MainTex;
        struct Input { float2 uv_MainTex; float4 color : COLOR; };

        void Paint(Input input, inout SurfaceOutput output)
        {
            half3 detail = tex2D(_MainTex, input.uv_MainTex).rgb;
            output.Albedo = input.color.rgb * lerp(.73, 1.23, detail);
            output.Alpha = input.color.a;
        }
        ENDCG
    }
}
