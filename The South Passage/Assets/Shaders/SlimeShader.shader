Shader "Custom/SlimeShader"
{
    HLSLINCLUDE

    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
    #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

    TEXTURE2D_X(_CameraOpaqueTexture);
    SAMPLER(sampler_CameraOpaqueTexture);

    TEXTURE2D_X(_Slime);
    SAMPLER(sampler_Slime);

    
    float4 SlimeFragment (Varyings input) : SV_Target
    {
        float4 color = SAMPLE_TEXTURE2D_X(_CameraOpaqueTexture, sampler_CameraOpaqueTexture, input.texcoord);
        return color* 2;
    }
    
    ENDHLSL
    
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        LOD 100
        ZWrite Off Cull Off
         
        Pass
        {
            Name "AtmosphereRenderPass"
            
            HLSLPROGRAM
            
            #pragma vertex Vert
            #pragma fragment SlimeFragment
            
            ENDHLSL
        }
    }
}
