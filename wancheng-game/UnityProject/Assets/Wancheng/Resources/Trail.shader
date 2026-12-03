Shader "Wancheng/Trail"
{
    Properties
    {
        _MainTex ("Earth detail", 2D) = "white" {}
        _BumpMap ("Mud relief", 2D) = "bump" {}
        _Photographic ("Use photographic material", Float) = 0
        _SpecColor ("Specular color", Color) = (0.29, 0.26, 0.22, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 180
        CGPROGRAM
        #pragma surface Surf BlinnPhong fullforwardshadows
        sampler2D _MainTex;
        sampler2D _BumpMap;
        half _Photographic;
        struct Input { float2 uv_MainTex; float4 color : COLOR; };
        void Surf(Input input, inout SurfaceOutput output)
        {
            float2 uv = input.uv_MainTex;
            half3 detail = tex2D(_MainTex, uv).rgb;
            half3 relief = tex2D(_BumpMap, uv * lerp(1.42, 1.0, _Photographic)).rgb * 2 - 1;
            half wet = input.color.a;
            half3 verge = detail * input.color.rgb;
            if (_Photographic > 0.5)
            {
                // A rotated second sample breaks up identical clumps where the texture repeats.
                half3 distantDetail = tex2D(_MainTex, float2(uv.y, -uv.x) * 0.37 + float2(0.32, 0.71)).rgb;
                half3 variation = lerp(detail, detail * (0.76 + distantDetail * 0.63), 0.58);
                verge = variation * (0.40 + input.color.rgb * 1.46);
            }
            output.Albedo = saturate(verge);
            output.Normal = normalize(half3(relief.xy * lerp(0.88, 0.37, wet), max(0.12, relief.z)));
            output.Gloss = lerp(0.02, 0.43, wet);
            output.Specular = lerp(0.08, 0.48, wet);
            output.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
