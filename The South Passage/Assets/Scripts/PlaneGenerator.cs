using System;
using UnityEngine;

[ExecuteAlways]
public class PlaneGenerator : MonoBehaviour
{
    [SerializeField] int resolution = 64;
    [SerializeField] float size = 100f;

    Mesh mesh;

    void OnEnable()
    {
        Initialize();
        GenerateMesh();
    }

    void OnValidate()
    {
        // Validate parameters here.
        resolution = Mathf.Max(1, resolution);

        // Don't generate the mesh directly here.
        // Schedule regeneration on the editor's main thread.
    }

    void Initialize()
    {
        if (mesh == null)
        {
            mesh = new Mesh();
            mesh.name = "Procedural Mesh";
            GetComponent<MeshFilter>().sharedMesh = mesh;
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        }
    }

    public void GenerateMesh()
    {
        // if (mesh == null)
        //     Initialize();

        mesh.Clear();

        // Generate vertices, triangles, normals, UVs...
        Vector3[] vertices = new Vector3[resolution * resolution];
        int[] triangles = new int[(resolution - 1) * (resolution - 1) * 6];
        Vector3 start = new Vector3(-size / 2, 0, -size / 2);
        for (int i = 0; i < resolution; i++)
        {
            for (int j = 0; j < resolution; j++)
            {
                Vector3 pos = start + new Vector3((float)i/(resolution - 1) * size, 0, (float)j/(resolution - 1) * size);
                vertices[i * resolution + j] = pos;
            }
        }
        
        int triIndex = 0;
        for (int i = 0; i < resolution - 1; i++)
        {
            for (int j = 0; j < resolution - 1; j++)
            {
                triangles[triIndex] = i * resolution + j;
                triangles[triIndex + 1] = i * resolution + j + 1;
                triangles[triIndex + 2] = (i + 1) * resolution + j;
                triangles[triIndex + 3] = (i + 1) * resolution + j;
                triangles[triIndex + 4] = i * resolution + j + 1;
                triangles[triIndex + 5] = (i + 1) * resolution + j + 1;

                triIndex += 6;
            }
        }
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
    }

    void OnDisable()
    {
        // Optional cleanup, depending on ownership.
    }
}
