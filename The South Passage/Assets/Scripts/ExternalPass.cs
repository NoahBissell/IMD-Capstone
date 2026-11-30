using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Apple;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

class ExternalPass : ScriptableRenderPass
{
    private RTHandle texHandle;
    private Material m_Material;

    class PassData
    {
        public TextureHandle texHandle;
    }

    public ExternalPass(RTHandle texHandle, Material mat)
    {
        this.texHandle = texHandle;
        this.m_Material = mat;
    }

    // RecordRenderGraph is where the RenderGraph handle can be accessed, through which render passes can be added to the graph.
    // FrameData is a context container through which URP resources can be accessed and managed.
    public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
    {
        const string passName = "External Pass";

        var resourceData = frameData.Get<UniversalResourceData>();

        TextureHandle trailImported = renderGraph.ImportTexture(texHandle);
        
        var destinationDesc = renderGraph.GetTextureDesc(resourceData.activeColorTexture);
        destinationDesc.name = $"CameraColor-{passName}";
        destinationDesc.clearBuffer = false;
        TextureHandle destination = renderGraph.CreateTexture(destinationDesc);
        
        var blitMaterialParameters = new RenderGraphUtils.BlitMaterialParameters(trailImported, destination, m_Material, 0);
        
        using (var builder = renderGraph.AddBlitPass(blitMaterialParameters, "SlimeBlit", returnBuilder: true))
        {
            builder.UseTexture(trailImported);
        }
        
        resourceData.cameraColor = destination;
    }
}

public class ExternalPassFeature : ScriptableRendererFeature
{
    public RTHandle tex;
    public RenderTexture rt;
    public Material mat;
    public int textureHeight;
    public int textureWidth;
    public int num;
    [Tooltip("The event where to inject the pass.")]
    public RenderPassEvent renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;

    private ExternalPass m_External_Pass;
    // private BlitAndSwapColorPass m_Blit_Pass;

    // Here you can create passes and do the initialization of them. This is called every time serialization happens.
    public override void Create()
    {
        // TextureDesc textureDesc = new TextureDesc(Vector2.one)
        // {
        //     colorFormat = GraphicsFormat.R8G8B8A8_UNorm,
        //     width = textureWidth,
        //     height = textureHeight,
        //     enableRandomWrite = true,
        //     name = "My temporary texture"
        // };
        // RenderingUtils.ReAllocateHandleIfNeeded(ref tex, textureDesc, name: "My render texture");
        // m_Blit_Pass = new BlitAndSwapColorPass();
        tex = RTHandles.Alloc(rt, false);
        m_External_Pass = new ExternalPass(tex, mat);
        
        // Configures where the render pass should be injected.
        m_External_Pass.renderPassEvent = renderPassEvent;
    }

    // Here you can inject one or multiple render passes in the renderer.
    // This method is called when setting up the renderer once per-camera.
    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        // Early exit if there are no materials.
        

        // m_Blit_Pass.Setup(material);
        renderer.EnqueuePass(m_External_Pass);
    }
}
