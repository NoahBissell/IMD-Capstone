using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// [ExecuteAlways]
public class WaveStampManager : MonoBehaviour
{
    private int _sumKernel;

    public int stampWidth;

    public int width;

    private List<WaveStamp> waves;
    public Texture2DArray stampTextures;

    // private RenderTexture rt;
    public ComputeShader stampShader;
    public Material mat;
    
    private ComputeBuffer _stampBuffer;


    private RTHandle rt;
    // public RTHandle rt2;
    

    // private SlimeComputePass slimePass;
    private ExternalPass pass;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
        // Begin();
    }

    

    private void OnEnable()
    {
        _sumKernel = stampShader.FindKernel("CSMain");
        
        rt = RTHandles.Alloc(width, width, colorFormat: GraphicsFormat.R16G16B16A16_UNorm, dimension: TextureDimension.Tex2D, depthBufferBits: DepthBits.None, enableRandomWrite: true);
        // rt2 = RTHandles.Alloc(width, width, colorFormat: GraphicsFormat.R16G16B16A16_UNorm, dimension: TextureDimension.Tex2D, depthBufferBits: DepthBits.None, enableRandomWrite: true);
        pass = new ExternalPass(rt, mat);
        // RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        
        waves = new List<WaveStamp>(FindObjectsByType<WaveStamp>());
        
        stampShader.SetInt("_NumStamps", stampTextures.depth);
        stampShader.SetInt("_NumWaves", waves.Count);
        stampShader.SetTexture(_sumKernel, "_StampTextures", stampTextures);

        _stampBuffer = new ComputeBuffer(waves.Count, sizeof(float) * 5 + sizeof(int));
        stampShader.SetBuffer(_sumKernel, "_Stamps", _stampBuffer);
    }
    
    private void OnBeginCamera(ScriptableRenderContext ctx, Camera cam)
    {
        // cam.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(pass);
    }
    
    private void OnDisable()
    {
        // RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
    }

    private void OnDestroy()
    {
        _stampBuffer.Release();
        rt?.Release();
        // rt2?.Release();
    }


    // Update is called once per frame
    void Update()
    {
        WaveStamp.WaveStampData[] waveData = new  WaveStamp.WaveStampData[waves.Count];
        for (int i = 0; i < waves.Count; i++)
        {
            waveData[i] = new()
            {
                position = new Vector2(waves[i].transform.position.x, waves[i].transform.position.z), 
                angle = waves[i].transform.eulerAngles.y,
                index = waves[i].texIndex,
                size = waves[i].size
            };
        }
        
        var cmd = CommandBufferPool.Get("Stamp");
        cmd.SetBufferData(_stampBuffer, waveData);
        
        cmd.SetComputeTextureParam(computeShader: stampShader, _sumKernel, "Result", rt);
        // cmd.SetComputeTextureParam(computeShader: slimeShader, _processKernel, "Process", rt2);
        cmd.DispatchCompute(stampShader, _sumKernel, (width + 1) / 8, (width + 1) / 8, 1);
        // cmd.CopyTexture(rt2, rt);

        Graphics.ExecuteCommandBuffer(cmd);
        Shader.SetGlobalTexture("_WaveStampTexture", rt);

        CommandBufferPool.Release(cmd);
    }
}