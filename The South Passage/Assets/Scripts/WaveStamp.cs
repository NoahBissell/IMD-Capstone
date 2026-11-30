using System;
using UnityEngine;

public class WaveStamp : MonoBehaviour
{
    public int texIndex;
    public Vector2 size;
    
    public struct WaveStampData
    {
        public Vector2 position;
        public float angle;
        public Vector2 size;
        public int index;
    }

    private void OnDrawGizmos()
    {
        Gizmos.DrawWireCube(transform.position, new Vector3(size.x, 0, size.y));
    }
}