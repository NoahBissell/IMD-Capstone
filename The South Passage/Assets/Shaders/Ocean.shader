Shader "Custom/Ocean"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        _WaveDirection("Wave Direction", Vector) = (0.5, 0, 0.5)
        _Amplitude("Amplitude", Float) = 2
        _WaveLength("Length", Float) = 2
        _WaveSpeed("Speed", Float) = 1
        _DeepColor("Deep Color", Color) = (0, 0, 1, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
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
                float3 positionWorld : TEXCOORD1;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            float3 _WaveDirection;
            float _Amplitude;
            float _WaveLength;
            float _WaveSpeed;
            float4 _DeepColor;

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                // OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                
                
                float3 positionWorld = TransformObjectToWorld(IN.positionOS);
                float height = _Amplitude * sin(dot(normalize(_WaveDirection.xz), positionWorld.xz) * _WaveLength + _Time * _WaveSpeed);
                positionWorld.y = height;
                OUT.positionHCS = TransformWorldToHClip(positionWorld);
                OUT.positionWorld = positionWorld;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;
                color = lerp(color, _DeepColor, IN.positionWorld.y / _Amplitude * 0.5 + 1);
                return color;
            }
            ENDHLSL
        }
    }
}
