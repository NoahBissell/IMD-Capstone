Shader "Custom/SlimeBlit"
{   
    Properties
    {
        _Color1 ("Red", Color) = (1, 0, 0, 1)
        _Color2 ("Blue", Color) = (0, 0, 1, 1)
        _Color3 ("Green", Color) = (0, 1, 0, 1)
    }
    SubShader
    {
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        ENDHLSL

        Tags { "RenderType"="Opaque" }
        LOD 100
        ZWrite Off Cull Off
        Pass
        {
            Name "SlimeBlit"

            HLSLPROGRAM

            float4 _Color1;
            float4 _Color2;
            
            #pragma vertex Vert
            #pragma fragment Frag

            float4 Frag (Varyings input) : SV_Target
            {
                float4 color = SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, input.texcoord).rgba;
                return color;
            }
            
            ENDHLSL
        }
    }
}
