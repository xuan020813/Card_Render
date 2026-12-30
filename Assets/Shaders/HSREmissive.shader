Shader "HSR/Emissive"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Emissive ("Emissive (HDR)", Color) = (2, 2, 2, 1)
        _FresnelColor ("Fresnel Color (HDR)", Color) = (1, 1, 1, 1)
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 3.0
        _FresnelStrength ("Fresnel Strength", Range(0, 6)) = 1.5
        _PulseSpeed ("Pulse Speed", Range(0, 6)) = 1.5
        _PulseAmount ("Pulse Amount", Range(0, 1)) = 0.25
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "HSREmissive"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewDir : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _Color; half4 _Emissive; half4 _FresnelColor;
                float _FresnelPower; float _FresnelStrength; float _PulseSpeed; float _PulseAmount;
            CBUFFER_END

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs vp = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs vn = GetVertexNormalInputs(IN.normalOS);
                OUT.positionHCS = vp.positionCS;
                OUT.normalWS = vn.normalWS;
                OUT.viewDir = GetWorldSpaceViewDir(vp.positionWS);
                return OUT;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(IN.viewDir);
                float fresnel = pow(1.0 - saturate(dot(N, V)), _FresnelPower);
                float pulse = 1.0 - _PulseAmount + _PulseAmount * (0.5 + 0.5 * sin(_Time.y * _PulseSpeed));
                float3 col = _Emissive.rgb * _Color.rgb * pulse;
                col += _FresnelColor.rgb * fresnel * _FresnelStrength * pulse;
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack "Unlit/Transparent"
}
