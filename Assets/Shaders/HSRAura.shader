Shader "HSR/Aura"
{
    Properties
    {
        _Color ("Color (HDR)", Color) = (0.4, 0.6, 1.0, 1)
        _Radius ("Radius", Range(0.01, 1)) = 0.5
        _Falloff ("Falloff", Range(0.5, 8)) = 2.5
        _PulseSpeed ("Pulse Speed", Range(0, 6)) = 1.2
        _PulseAmount ("Pulse Amount", Range(0, 1)) = 0.2
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "HSRAura"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _Color; float _Radius; float _Falloff; float _PulseSpeed; float _PulseAmount;
            CBUFFER_END

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                float2 c = IN.uv - 0.5;
                float d = length(c) * 2.0;
                float core = saturate(1.0 - d / _Radius);
                float halo = pow(core, _Falloff);
                float pulse = 1.0 - _PulseAmount + _PulseAmount * (0.5 + 0.5 * sin(_Time.y * _PulseSpeed));
                return half4(_Color.rgb * halo * pulse, 1.0);
            }
            ENDHLSL
        }
    }

    FallBack "Unlit/Transparent"
}
