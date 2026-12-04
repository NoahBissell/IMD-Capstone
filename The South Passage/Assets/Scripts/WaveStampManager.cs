using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[ExecuteAlways]
public class WaveStampManager : MonoBehaviour
{
    private int _sumKernel;

    public int stampWidth;

    public int width;
    public float amplitude;

    public List<OceanManager.GerstnerWave> gerstnerWaves;
    private List<WaveStamp> waveStamps;
    public Texture2DArray stampTextures;

    // private RenderTexture rt;
    public ComputeShader stampShader;
    public Material mat;
    
    private ComputeBuffer _stampBuffer;
    private ComputeBuffer _waveBuffer;

    // private RTHandle rt;
    public RenderTexture target;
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
        // target = new RenderTexture(width, width, 0, RenderTextureFormat.ARGBFloat);
        //
        // target.enableRandomWrite = true;
        // target.Create();
        
        _sumKernel = stampShader.FindKernel("CSMain");
        
        // rt = RTHandles.Alloc(width, width, colorFormat: GraphicsFormat.R16G16B16A16_UNorm, dimension: TextureDimension.Tex2D, depthBufferBits: DepthBits.None, enableRandomWrite: true);
        // rt2 = RTHandles.Alloc(width, width, colorFormat: GraphicsFormat.R16G16B16A16_UNorm, dimension: TextureDimension.Tex2D, depthBufferBits: DepthBits.None, enableRandomWrite: true);
        // pass = new ExternalPass(rt, mat);
        // RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        
        waveStamps = new List<WaveStamp>(FindObjectsByType<WaveStamp>());
        
        stampShader.SetInt("_NumGerstnerWaves", gerstnerWaves.Count);
        stampShader.SetInt("_NumStampTextures", stampTextures.depth);
        stampShader.SetInt("_NumWaveStamps", waveStamps.Count);
        stampShader.SetFloat("_Amplitude", amplitude);
        stampShader.SetTexture(_sumKernel, "_StampTextures", stampTextures);

        _stampBuffer = new ComputeBuffer(waveStamps.Count, sizeof(float) * 5 + sizeof(int));
        stampShader.SetBuffer(_sumKernel, "_Stamps", _stampBuffer);

        _waveBuffer = new ComputeBuffer(gerstnerWaves.Count, sizeof(float) * 6);
        stampShader.SetBuffer(_sumKernel, "_Waves", _waveBuffer);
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
        target?.Release();
        // rt2?.Release();
    }


    // Update is called once per frame
    void Update()
    {
        WaveStamp.WaveStampData[] waveData = new  WaveStamp.WaveStampData[waveStamps.Count];
        for (int i = 0; i < waveStamps.Count; i++)
        {
            waveData[i] = new()
            {
                position = new Vector2(waveStamps[i].transform.position.x, waveStamps[i].transform.position.z), 
                angle = waveStamps[i].transform.eulerAngles.y,
                index = waveStamps[i].texIndex,
                size = waveStamps[i].size
            };
        }
        
        var cmd = CommandBufferPool.Get("Stamp");
        cmd.SetBufferData(_stampBuffer, waveData);
        cmd.SetComputeFloatParam(stampShader, "_Time", Time.time);

        cmd.SetComputeTextureParam(computeShader: stampShader, _sumKernel, "Result", target);
        // cmd.SetComputeTextureParam(computeShader: slimeShader, _processKernel, "Process", rt2);
        cmd.DispatchCompute(stampShader, _sumKernel, (width + 1) / 8, (width + 1) / 8, 1);
        // cmd.CopyTexture(rt2, rt);
        Graphics.ExecuteCommandBuffer(cmd);
        Shader.SetGlobalTexture("_WaveStampTexture", target);

        CommandBufferPool.Release(cmd);
    }
}