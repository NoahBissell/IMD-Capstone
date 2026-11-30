using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using Random = UnityEngine.Random;

public class SlimeManager : MonoBehaviour
{
    private int _slimeKernel;

    private int _processKernel;
    // private RenderTexture rt;
    public ComputeShader slimeShader;
    public Material mat;
    public int width;
    public int height;
    public float speed;
    public float radius;
    public float evaporateSpeed;
    public float diffuseSpeed;
    public float sampleDistance;
    public int sensorSize;
    public float angleOffset;
    public float turnSpeed;
    public float turnRandomness;
    public float maxTurn = 1;
    public ComputeBuffer agentBuffer;
    public float timeStep;

    public int agentCount = 100;
    public RenderTexture rend;
    public RTHandle rt;
    public RTHandle rt2;
    public struct Agent
    {
        public Vector2 position;
        public float angle;
    }

    // private SlimeComputePass slimePass;
    private ExternalPass pass;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
        Begin();
    }

    public void Begin()
    {
        _slimeKernel = slimeShader.FindKernel("Slime");
        _processKernel = slimeShader.FindKernel("FadeSlime");
        slimeShader.SetInt("numAgents", agentCount);
        slimeShader.SetFloat("speed", speed);
        slimeShader.SetFloat("evaporateSpeed", evaporateSpeed);
        slimeShader.SetFloat("diffuseSpeed", diffuseSpeed);
        slimeShader.SetFloat("sampleDistance", sampleDistance);
        slimeShader.SetFloat("angleOffset", angleOffset);
        slimeShader.SetInt("sensorSize", sensorSize);
        slimeShader.SetFloat("turnSpeed", turnSpeed);
        slimeShader.SetFloat("turnRandomness", turnRandomness);
        slimeShader.SetInt("width", width);
        slimeShader.SetInt("height", height);
        slimeShader.SetFloat("maxTurn", maxTurn);
        
        float invSimSize = 1000.0f / Mathf.Sqrt(width * height);
        print(invSimSize);
        slimeShader.SetFloat("invSimSize", invSimSize);

        Agent[] agents = new Agent[agentCount];
        for (int i = 0; i < agentCount; i++)
        {
            agents[i] = new Agent();
            agents[i].position = Random.insideUnitCircle * radius + new Vector2(width / 2f, height / 2f);
            agents[i].angle = Random.Range(0f, 2 * Mathf.PI);
        }
        agentBuffer = new ComputeBuffer(agentCount, sizeof(float) * 3);
        agentBuffer.SetData(agents);
        slimeShader.SetBuffer(_slimeKernel, "Agents", agentBuffer);
        slimeShader.SetBuffer(_processKernel, "Agents", agentBuffer);
    }

    private void OnEnable()
    {
        rt = RTHandles.Alloc(width, height, colorFormat: GraphicsFormat.R16G16B16A16_UNorm, dimension: TextureDimension.Tex2D, depthBufferBits: DepthBits.None, enableRandomWrite: true);
        rt2 = RTHandles.Alloc(width, height, colorFormat: GraphicsFormat.R16G16B16A16_UNorm, dimension: TextureDimension.Tex2D, depthBufferBits: DepthBits.None, enableRandomWrite: true);
        pass = new ExternalPass(rt2, mat);
        RenderPipelineManager.beginCameraRendering += OnBeginCamera;
    }
    
    private void OnBeginCamera(ScriptableRenderContext ctx, Camera cam)
    {
        cam.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(pass);
    }
    
    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
    }

    private void OnDestroy()
    {
        agentBuffer.Release();
        rt?.Release();
        rt2?.Release();
    }


    // Update is called once per frame
    void Update()
    {
        var cmd = CommandBufferPool.Get("Slime sim");
        cmd.SetComputeFloatParam(slimeShader, "deltaTime", timeStep);
        cmd.SetComputeFloatParam(slimeShader, "time",  Time.time);
        cmd.SetComputeTextureParam(computeShader: slimeShader, _slimeKernel, "Result", rt);
        cmd.DispatchCompute(slimeShader, _slimeKernel, (agentCount + 1) / 64, 1, 1);
        
        cmd.SetComputeFloatParam(slimeShader, "deltaTime", Time.deltaTime);

        cmd.SetComputeTextureParam(computeShader: slimeShader, _processKernel, "Result", rt);
        cmd.SetComputeTextureParam(computeShader: slimeShader, _processKernel, "Process", rt2);
        cmd.DispatchCompute(slimeShader, _processKernel, (width + 1) / 8, (height + 1) / 8, 1);
        cmd.CopyTexture(rt2, rt);
        Graphics.ExecuteCommandBuffer(cmd);
        CommandBufferPool.Release(cmd);
    }

    
}
