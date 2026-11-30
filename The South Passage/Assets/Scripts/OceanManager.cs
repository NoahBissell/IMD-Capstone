using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[ExecuteAlways]
public class OceanManager : MonoBehaviour
{
    [Serializable]
    public class GerstnerWave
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

    public GerstnerWave[] surfaceWaves;

    public Material material;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnEnable()
    {
        SetMaterialParameters();
    }

    private void SetMaterialParameters()
    {
        for (int i = 0; i < surfaceWaves.Length; i++)
        {
            material.SetMatrix("_Wave" + i, surfaceWaves[i].GetMatrix());
        }
    }

    private void OnValidate()
    {
        SetMaterialParameters();
    }
}
