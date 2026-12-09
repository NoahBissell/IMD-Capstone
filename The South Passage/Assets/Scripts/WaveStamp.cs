using System;
using UnityEngine;

public class WaveStamp : MonoBehaviour
{
    public int texIndex;
    public Vector2 size;
    public float height;
    
    public struct WaveStampData
    {
        public Vector2 position;
        public float angle;
        public Vector2 size;
        public float height;
        public int index;
    }

    private void OnDrawGizmos()
    {
        Gizmos.DrawWireCube(transform.position + Vector3.up * height / 2, new Vector3(size.x, height, size.y));
    }
}