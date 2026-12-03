Shader "Hidden/Wancheng/BattlefieldGrade"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
        _ContactStrength ("Contact shadow", Range(0, 1)) = .46
        _ContrastBlend ("Grade", Range(0, 1)) = .87
        _EyeOpening ("Eyelid aperture", Range(0, 1)) = 1
        _Defocus ("Defocus", Range(0, 1)) = 0
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Tone
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            half _ContactStrength, _ContrastBlend;
            half _EyeOpening, _Defocus;

            float Occluder(float2 uv, float eyeDepth, float2 offset)
            {
                float other = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv + offset));
                float gap = eyeDepth - other;
                return smoothstep(.032, .16, gap) * (1 - smoothstep(.19, .46, gap));
            }

            half4 Tone(v2f_img i) : SV_Target
            {
                half3 color = tex2D(_MainTex, i.uv).rgb;
                if (_Defocus > .012)
                {
                    float2 blur = abs(_MainTex_TexelSize.xy) * (1.25 + _Defocus * 5.9);
                    float2 across = float2(blur.x, 0);
                    float2 down = float2(0, blur.y);
                    half3 soft = (tex2D(_MainTex, i.uv + across).rgb + tex2D(_MainTex, i.uv - across).rgb +
                        tex2D(_MainTex, i.uv + down).rgb + tex2D(_MainTex, i.uv - down).rgb) * 2;
                    soft += tex2D(_MainTex, i.uv + across + down).rgb + tex2D(_MainTex, i.uv - across + down).rgb +
                        tex2D(_MainTex, i.uv + across - down).rgb + tex2D(_MainTex, i.uv - across - down).rgb;
                    color = lerp(color, (color * 4 + soft) / 16, _Defocus * .94);
                }
                float2 uv = i.uv;
                #if UNITY_UV_STARTS_AT_TOP
                if (_MainTex_TexelSize.y < 0)
                    uv.y = 1 - uv.y;
                #endif
                if (_ContactStrength > .01)
                {
                    float d = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv));
                    if (d < 28 && d > .45)
                    {
                        float2 radius = abs(_MainTex_TexelSize.xy) * clamp(18 / d, 1.9, 9.0);
                        float occ = Occluder(uv, d, float2(radius.x, 0)) + Occluder(uv, d, float2(-radius.x, 0));
                        occ += Occluder(uv, d, float2(0, radius.y)) + Occluder(uv, d, float2(0, -radius.y));
                        occ += Occluder(uv, d, radius * float2(.7, .7)) + Occluder(uv, d, radius * float2(-.7, -.7));
                        color *= 1 - occ / 6 * _ContactStrength * (1 - smoothstep(9, 28, d));
                    }
                }

                half3 baseTone = saturate(color);
                half luma = dot(baseTone, half3(.2126, .7152, .0722));
                half3 contrasted = baseTone + (baseTone - .43) * (.18 * (1 - abs(luma - .44)));
                half3 palette = lerp(half3(.92, 1.005, 1.09), half3(1.046, 1.017, .977), smoothstep(.14, .71, luma));
                half3 graded = lerp(dot(contrasted, half3(.2126, .7152, .0722)), contrasted, .96) * palette;
                half2 edge = (i.uv - .5) * half2(1.14, .87);
                graded *= 1 - .11 * smoothstep(.21, .57, length(edge));
                color = saturate(lerp(baseTone, graded, _ContrastBlend));
                if (_EyeOpening < .995)
                {
                    float2 eye = i.uv - float2(.5, .48);
                    float arch = 1 - .75 * eye.x * eye.x;
                    float slit = _EyeOpening * .60 * arch;
                    half throughLids = smoothstep(-.038, .034, slit - abs(eye.y)) * smoothstep(0, .08, _EyeOpening);
                    color *= lerp(throughLids, 1, smoothstep(.80, .99, _EyeOpening));
                }
                return half4(color, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
