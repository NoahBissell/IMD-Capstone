using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using KBCore.Refs;
using Unity.Collections;
using Unity.Mathematics;

[ExecuteAlways]
public class WaveStampManager : MonoBehaviour
{
    [Serializable]
    public struct GerstnerWave
    {
        public float waveLength;
        public float waveHeight;
        public float peakSharpness;
        public Vector3 direction;

        public Matrix4x4 GetMatrix()
        {
            return new Matrix4x4(
                Vector4.one * waveLength,
                Vector4.one * waveHeight,
                Vector4.one * peakSharpness,
                new Vector4(direction.x, direction.y, direction.z, 0));

        }
    }
    
    private int _sumKernel;

    public int stampWidth;

    public float planeSize;

    public float foamThreshold;
    public float scatteringThreshold;
    [ColorUsage(true, true)]
    public Color scatteringColor;
    public Color waterColor;
    public Vector2 normalStrength;
    
    public int width;
    // public float amplitude;

    public List<GerstnerWave> gerstnerWaves;
    [SerializeField, Scene] public List<WaveStamp> waveStamps;
    public Texture2DArray stampTextures;

    public Texture2DArray stampNormals;

    // public Texture2D tex;
    // private RenderTexture rt;
    public ComputeShader stampShader;
    public Material mat;
    
    private ComputeBuffer _stampBuffer;
    private ComputeBuffer _waveBuffer;

    // private RTHandle rt;
    public RenderTexture target;

    public RenderTexture normal;

    public RenderTexture foam;

    public int numStampsMaxWaveHeight;

    public float maxAmp;
    // public RTHandle rt2;
    

    // private SlimeComputePass slimePass;
    // private ExternalPass pass;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
        // Begin();
    }
    
    private void SetMaterialParameters()
    {
        for (int i = 0; i < gerstnerWaves.Count; i++)
        {
            mat.SetMatrix("_Wave" + i, gerstnerWaves[i].GetMatrix());
        }
    }

    private void OnValidate()
    {
        this.ValidateRefs();
        // SetMaterialParameters();
        
        SetParameters();
    }

    void SetParameters()
    {
        _sumKernel = stampShader.FindKernel("CSMain");
        
        maxAmp = 0;
        foreach(GerstnerWave w in gerstnerWaves)
        {
            maxAmp += w.peakSharpness / (Mathf.PI * 2 / w.waveLength);
        }

        waveStamps.Sort((x, y) => (int)Mathf.Sign(y.height - x.height));
        for (int i = 0; i < numStampsMaxWaveHeight; i++)
            maxAmp += waveStamps[i].height;
        
        mat.SetFloat("_Amplitude", maxAmp);
        mat.SetFloat("_PlaneSize", planeSize);
        mat.SetVector("_NormalStrength", normalStrength);
        mat.SetColor("_ScatteringColor", scatteringColor);
        mat.SetColor("_WaterColor", waterColor);
        mat.SetFloat("_ScatteringThreshold", scatteringThreshold);
                
        stampShader.SetFloat("_PlaneSize", planeSize);
        stampShader.SetInt("_NumGerstnerWaves", gerstnerWaves.Count);
        stampShader.SetInt("_NumStampTextures", stampTextures.depth);
        stampShader.SetInt("_NumWaveStamps", waveStamps.Count);
        stampShader.SetFloat("_Amplitude", maxAmp);
        stampShader.SetTexture(_sumKernel, "_StampTextures", stampTextures);
        stampShader.SetTexture(_sumKernel, "_StampNormals", stampNormals);
        stampShader.SetFloat("_FoamThreshold", foamThreshold);

        if(_waveBuffer != null && _waveBuffer.IsValid())
            _waveBuffer?.SetData(gerstnerWaves);
    }

    public Vector3 
        SampleGerstnerDisplacement(Vector3 position)
    {
        Vector3 offset = Vector3.zero;
        float3 tangent = new float3(0, 0, 1);
        float3 binormal = new float3(1, 0, 0);
        foreach (var wave in gerstnerWaves)
        {
            float3 o = CalculateGerstner(wave, position, ref tangent, ref binormal);
            position += (Vector3)o;
            offset += (Vector3)o;
        }
        return offset;
    }

    // public Vector3 SampleGerstnerAcceleration(Vector3 position)
    // {
    //     
    // }

    public Vector3 SampleWater(Vector3 position)
    {
        Vector3 samplePosition = ApproximateGerstnerSamplePosition(position);

        Vector3 offset = Vector3.zero;
        foreach (var stamp in waveStamps)
        {
            float cosine = math.cos(stamp.transform.rotation.y);
            float sine = math.sin(stamp.transform.rotation.y);
            float2 off = new float2(samplePosition.x, samplePosition.z) - new float2(stamp.transform.position.x, stamp.transform.position.z);
            float2x2 rs = new float2x2(cosine / stamp.size.x, sine, -sine, cosine / stamp.size.y);
            float2 uv = math.mul(rs, off) + 0.5f;
            if (uv.x < 0 || uv.y < 0 || uv.x > 1 || uv.y > 1) continue;
            // Debug.Log((int2)(uv * (stampWidth - 1)));
            Color sample = GetPixelBilinearFast(stampTextures, uv, stamp.texIndex);
            offset += new Vector3(0, sample.r, 0) * stamp.height;
        }

        offset += SampleGerstnerDisplacement(samplePosition);
        return offset;
    }
    
    public Color GetPixelBilinearFast(
        Texture2DArray texArray,
        float2 uv,
        int slice,
        int mipLevel = 0)
    {
        NativeArray<Color32> data = texArray.GetPixelData<Color32>(mipLevel, slice);

        int mipWidth = Mathf.Max(1, texArray.width >> mipLevel);
        int mipHeight = Mathf.Max(1, texArray.height >> mipLevel);

        // Clamp coordinates
        float x = Mathf.Clamp(uv.x * mipWidth - 0.5f, 0, mipWidth - 1);
        float y = Mathf.Clamp(uv.y * mipHeight - 0.5f, 0, mipHeight - 1);

        int x0 = Mathf.FloorToInt(x);
        int y0 = Mathf.FloorToInt(y);
        int x1 = Mathf.Min(x0 + 1, mipWidth - 1);
        int y1 = Mathf.Min(y0 + 1, mipHeight - 1);

        float tx = x - x0;
        float ty = y - y0;

        Color c00 = data[y0 * mipWidth + x0];
        Color c10 = data[y0 * mipWidth + x1];
        Color c01 = data[y1 * mipWidth + x0];
        Color c11 = data[y1 * mipWidth + x1];

        Color bottom = Color.LerpUnclamped(c00, c10, tx);
        Color top = Color.LerpUnclamped(c01, c11, tx);

        return Color.LerpUnclamped(bottom, top, ty);
    }
    
    float3 CalculateGerstner (
        GerstnerWave wave, float3 p, ref float3 tangent, ref float3 binormal
    ) {
        float steepness = wave.peakSharpness;
        float wavelength = wave.waveLength;
        float k = 2 * math.PI / wavelength;
        float c = (float)math.sqrt(9.8 / k);
        float2 d = math.normalize(((float3)wave.direction).xz);
        float f = k * (math.dot(d, p.xz) - c * Time.time);
        float a = steepness / k;

        tangent += new float3(
            -d.x * d.x * (steepness * math.sin(f)),
            d.x * (steepness * math.cos(f)),
            -d.x * d.y * (steepness * math.sin(f))
        );
        binormal += new float3(
            -d.x * d.y * (steepness * math.sin(f)),
            d.y * (steepness * math.cos(f)),
            -d.y * d.y * (steepness * math.sin(f))
        );
        return new float3(
            d.x * (a * math.cos(f)),
            a * math.sin(f),
            d.y * (a * math.cos(f))
        );
    }

    public Vector3 ApproximateGerstnerSamplePosition(Vector3 p, int numIterations = 4)
    {
        Vector3 displacement = SampleGerstnerDisplacement(p);
        for (int i = 0; i < numIterations; i++)
        {
            displacement = SampleGerstnerDisplacement(p - displacement);
        }

        return p - displacement;
    }    

    private void OnEnable()
    {

        _stampBuffer = new ComputeBuffer(waveStamps.Count, sizeof(float) * 6 + sizeof(int));
        // _stampBuffer.SetData(waveStamps);
        stampShader.SetBuffer(_sumKernel, "_Stamps", _stampBuffer);

        _waveBuffer = new ComputeBuffer(gerstnerWaves.Count, sizeof(float) * 6);
        stampShader.SetBuffer(_sumKernel, "_Waves", _waveBuffer);

        if(!normal.IsCreated())
            normal.Create();
        if(!target.IsCreated())
            target.Create();
        if (!foam.IsCreated())
            foam.Create();
        
        SetParameters();
    }    

    // private void OnBeginCamera(ScriptableRenderContext ctx, Camera cam)
    // {
    //     // cam.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(pass);
    // }
    
    private void OnDisable()
    {
        _stampBuffer?.Release();
        target?.Release();
        _waveBuffer?.Release();
        foam?.Release();
        normal?.Release();
    }

    // private void OnDestroy()
    // {
    //     _stampBuffer.Release();
    //     target?.Release();
    //     // rt2?.Release();
    // }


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
                height = waveStamps[i].height,
                size = waveStamps[i].size
            };
        }
        
        mat.SetVector("_CameraPosition", Camera.main.transform.position);
        
        var cmd = CommandBufferPool.Get("Stamp");
        if (_stampBuffer != null && _stampBuffer.IsValid())
        {
            // print("Valid");
            cmd.SetBufferData(_stampBuffer, waveData);
        }

        cmd.SetComputeFloatParam(stampShader, "_Time", Time.time);
        cmd.SetComputeVectorParam(stampShader, "_CameraPosition", Camera.main.transform.position);
        cmd.SetComputeTextureParam(computeShader: stampShader, _sumKernel, "Result", target);
        cmd.SetComputeTextureParam(computeShader: stampShader, _sumKernel, "Normal", normal);
        cmd.SetComputeTextureParam(computeShader: stampShader, _sumKernel, "Foam", foam);
        // cmd.SetComputeTextureParam(computeShader: slimeShader, _processKernel, "Process", rt2);
        cmd.DispatchCompute(stampShader, _sumKernel, (width + 1) / 8, (width + 1) / 8, 1);
        // cmd.CopyTexture(rt2, rt);
        Graphics.ExecuteCommandBuffer(cmd);
        Shader.SetGlobalTexture("_WaveStampTexture", target);
        Shader.SetGlobalTexture("_WaveStampNormal", normal);
        Shader.SetGlobalTexture("_WaveStampFoam", foam);

        CommandBufferPool.Release(cmd);
    }
}