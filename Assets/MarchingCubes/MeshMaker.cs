using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class MeshMaker : MonoBehaviour
{
    private MeshFilter _meshFilter;
    private Mesh _mesh;

    private List<Vector3> _vertices;
    private List<int> _triangles;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        _meshFilter = GetComponent<MeshFilter>();
        
        InstantiateMesh();
        AddTriangle(Vector3.zero, Vector3.back, Vector3.down);
        FinalizeMesh();
    }
    
    // Call before adding triangles to mesh
    public void InstantiateMesh()
    {
        _mesh = new Mesh();
        _mesh.name = "MarchingCubesMesh";
        _mesh.MarkDynamic();

        _vertices = new List<Vector3>();
    }
    
    // TODO: Optimize to reuse vertices
    public void AddTriangle(Vector3 v1, Vector3 v2, Vector3 v3)
    {
        _vertices.AddRange(new [] { v1, v2, v3 });
    }

    public void FinalizeMesh()
    {
        _mesh.vertices = _vertices.ToArray();
        _mesh.triangles = Enumerable.Range(0, _vertices.Count).ToArray();
        
        _meshFilter.mesh = _mesh;
    }
}
