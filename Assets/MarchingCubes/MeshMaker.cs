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

    public bool IncludeCollider;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }
    
    // Call before adding triangles to mesh
    public void InstantiateMesh()
    {
        if (_meshFilter == null)
            _meshFilter = GetComponent<MeshFilter>();

        if (_mesh == null)
        {
            _mesh = new Mesh();
            _mesh.name = "MarchingCubesMesh";
            _mesh.MarkDynamic();
        }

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
        _mesh.RecalculateNormals();

        if (IncludeCollider)
        {
            GetComponent<MeshCollider>().sharedMesh = _mesh;
        }
        
        _meshFilter.mesh = _mesh;
    }
}
