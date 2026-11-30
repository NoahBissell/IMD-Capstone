using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Apple;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

class SlimeComputePass : ScriptableRenderPass
{
    private ComputeShader m_ComputeShader;
    private Material m_Material;
    private int height;
    private int width;
    private int num;

    private RTHandle slimeTexture;
    private RTHandle trailTexture;

    class PassData
    {
        public ComputeShader cs;
        public Material material;
        public TextureHandle slimeTexture;
        public TextureHandle processTexture;
        public int width;
        public int height;
        public int num;
        public int passIndex;
    }

    public SlimeComputePass(ComputeShader computeShader, Material material, RTHandle slimeTex, RTHandle trailTex, int width, int height, int num)
    {
        m_ComputeShader = computeShader;
        m_Material = material;
        slimeTexture = slimeTex;
        trailTexture = trailTex;
        this.width = width;
        this.height = height;
        this.num = num;
    }

    // This static method is passed as the RenderFunc delegate to the RenderGraph render pass.
    // It is used to execute draw commands.
    static void ExecuteComputePass(PassData data, ComputeGraphContext cgContext)
    {
        // Attaches the compute buffers.
        // cgContext.cmd.SetBufferData(data.input, data.bufferData);
        // cgContext.cmd.SetComputeBufferParam(data.cs, data.cs.FindKernel("CSMain"), "inputData", data.input);
        // cgContext.cmd.SetComputeBufferParam(data.cs, data.cs.FindKernel("CSMain"), "outputData", data.output);
        // Dispatches the compute shader with a given kernel as entrypoint.
        cgContext.cmd.SetComputeIntParam(data.cs, "width", data.width);
        cgContext.cmd.SetComputeIntParam(data.cs, "height", data.height);
        cgContext.cmd.SetComputeFloatParam(data.cs, "deltaTime", Time.deltaTime);
        cgContext.cmd.SetComputeFloatParam(data.cs, "time", Time.time);
        cgContext.cmd.SetComputeTextureParam(data.cs, data.cs.FindKernel("Slime"), "Result", data.slimeTexture);
        // The amount of thread groups determines how many groups to execute of the kernel.
        cgContext.cmd.DispatchCompute(data.cs, data.cs.FindKernel("Slime"), (data.num + 1) / 64, 1, 1);
    }
    
    static void ExecuteBlurPass(PassData data, ComputeGraphContext cgContext)
    {
        // Attaches the compute buffers.
        // cgContext.cmd.SetBufferData(data.input, data.bufferData);
        // cgContext.cmd.SetComputeBufferParam(data.cs, data.cs.FindKernel("CSMain"), "inputData", data.input);
        // cgContext.cmd.SetComputeBufferParam(data.cs, data.cs.FindKernel("CSMain"), "outputData", data.output);
        // Dispatches the compute shader with a given kernel as entrypoint.
        cgContext.cmd.SetComputeIntParam(data.cs, "width", data.width);
        cgContext.cmd.SetComputeIntParam(data.cs, "height", data.height);
        cgContext.cmd.SetComputeFloatParam(data.cs, "deltaTime", Time.deltaTime);
        cgContext.cmd.SetComputeFloatParam(data.cs, "time", Time.time);
        cgContext.cmd.SetComputeTextureParam(data.cs, data.cs.FindKernel("FadeSlime"), "Result", data.slimeTexture);
        cgContext.cmd.SetComputeTextureParam(data.cs, data.cs.FindKernel("FadeSlime"), "Process", data.processTexture);

        // The amount of thread groups determines how many groups to execute of the kernel.
        cgContext.cmd.DispatchCompute(data.cs, data.cs.FindKernel("FadeSlime"), (data.width + 1) / 8, (data.height + 1) / 8, 1);
    }
    
    // RecordRenderGraph is where the RenderGraph handle can be accessed, through which render passes can be added to the graph.
    // FrameData is a context container through which URP resources can be accessed and managed.
    public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
    {
        const string passName = "Slime Custom Pass";
        
        var resourceData = frameData.Get<UniversalResourceData>();
        
        // TextureDesc slimeTargetDesc = new TextureDesc(width, height);
        // // slimeTargetDesc.filterMode = FilterMode.Point;
        // slimeTargetDesc.format = GraphicsFormat.R8G8B8A8_SRGB;
        // slimeTargetDesc.enableRandomWrite = true;
        // slimeTargetDesc.msaaSamples = 0;
        // slimeTargetDesc.name = "Slime target";
        // slimeTargetDesc.dimension = TextureDimension.Tex2DArray;
        // slimeTargetDesc.depthBufferBits = DepthBits.None;
        //
        // TextureHandle slimeTarget = renderGraph.CreateTexture(slimeTargetDesc);
        
        TextureHandle slimeTarget = renderGraph.ImportTexture(slimeTexture);
        TextureHandle trailTarget = renderGraph.ImportTexture(trailTexture);
        // TextureDesc tmpDesc = new TextureDesc(slimeTargetDesc);
        // TextureHandle tempSlime = renderGraph.CreateTexture(tmpDesc);
        
        // var blitParams = new RenderGraphUtils.BlitMaterialParameters(slimeTarget, tempSlime, null, 0);
        // renderGraph.AddCopyPass(slimeTarget, tempSlime);
        
        // Starts the recording of the render graph pass given the name of the pass
        // and outputting the data used to pass data to the execution of the render function.
        // Notice that we use "AddComputePass" when we are working with compute.
        using (var builder = renderGraph.AddComputePass("ComputePass", out PassData passData))
        {
            // Set the pass data so the data can be transferred from the recording to the execution.
            passData.cs = m_ComputeShader;

            // passData.t = slimeTarget;
            passData.slimeTexture = slimeTarget;
            builder.UseTexture(slimeTarget, AccessFlags.Write);

            passData.width = width;
            passData.height = height;
            passData.num = num;
            // passData.input = m_InputBufferHandle;
            // passData.output = m_OutputBufferHandle;
            // passData.bufferData = inputData;

            // Log input data in the console to show before and after
            // Debug.Log($"Input Data: {string.Join(",", inputData)}");

            // UseBuffer is used to set up render graph dependencies together with read and write flags.
            // builder.UseBuffer(passData.input, AccessFlags.Read);
            // builder.UseBuffer(passData.output, AccessFlags.Write);

            // The execution function is also called SetRenderFunc for compute passes.
            builder.SetRenderFunc(static (PassData data, ComputeGraphContext cgContext) =>
                ExecuteComputePass(data, cgContext));
            // builder.SetGlobalTextureAfterPass(slimeTarget, Shader.PropertyToID("_Slime"));
        }

        // TextureDesc slimeProcessDesc = new TextureDesc(slimeTexture.rt);
        // slimeProcessDesc.name = "Slime process";
        // TextureHandle slimeProcess = renderGraph.CreateTexture(slimeProcessDesc);

        using (var builder = renderGraph.AddComputePass("Blur Pass", out PassData passData))
        {
            passData.cs = m_ComputeShader;

            // passData.t = slimeTarget;
            builder.UseTexture(trailTarget, AccessFlags.Write);
            builder.UseTexture(slimeTarget, AccessFlags.Read);
            
            passData.processTexture = trailTarget;
            passData.slimeTexture = slimeTarget;
            passData.width = width;
            passData.height = height;
            passData.num = num;
            builder.SetRenderFunc(static (PassData data, ComputeGraphContext cgContext) => ExecuteBlurPass(data, cgContext));
        }
        
        
        
        var destinationDesc = renderGraph.GetTextureDesc(resourceData.activeColorTexture);
        destinationDesc.name = $"CameraColor-{passName}";
        destinationDesc.clearBuffer = false;
        TextureHandle destination = renderGraph.CreateTexture(destinationDesc);
        
        var blitMaterialParameters = new RenderGraphUtils.BlitMaterialParameters(trailTarget, destination, m_Material, 0);
        
        // using (var builder = renderGraph.AddBlitPass(blitMaterialParameters, "SlimeBlit", returnBuilder: true))
        // {
        //     builder.UseTexture(trailTarget);
        // }
        renderGraph.AddBlitPass(blitMaterialParameters, "SlimeBlit");
        
        resourceData.cameraColor = destination;
    }
}

// public class SlimeRendererFeature : ScriptableRendererFeature
// {    
//     [Tooltip("The material used when making the blit operation.")]
//     public Material material;
//     public ComputeShader cs;
//     public int textureHeight;
//     public int textureWidth;
//     public int num;
//     [Tooltip("The event where to inject the pass.")]
//     public RenderPassEvent renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
//
//     private SlimeComputePass m_Slime_Pass;
//     // private BlitAndSwapColorPass m_Blit_Pass;
//
//     // Here you can create passes and do the initialization of them. This is called every time serialization happens.
//     public override void Create()
//     {
//         // m_Blit_Pass = new BlitAndSwapColorPass();
//         m_Slime_Pass = new SlimeComputePass(cs, material, textureWidth, textureHeight, num);
//
//         // Configures where the render pass should be injected.
//         m_Slime_Pass.renderPassEvent = renderPassEvent;
//     }
//
//     // Here you can inject one or multiple render passes in the renderer.
//     // This method is called when setting up the renderer once per-camera.
//     public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
//     {
//         // Early exit if there are no materials.
//         if (material == null)
//         {
//             Debug.LogWarning(this.name + " material is null and will be skipped.");
//             return;
//         }
//
//         // m_Blit_Pass.Setup(material);
//         renderer.EnqueuePass(m_Slime_Pass);
//     }
// }
