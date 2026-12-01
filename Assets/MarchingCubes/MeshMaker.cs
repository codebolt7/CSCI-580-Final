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
        triangles = new List<Triangle>();
        
        Debug.Log("Mesh Instantiated, _vertices: " + _vertices.Count);
        Debug.Log("Mesh Instantiated, triangles: " + triangles.Count);
    }
    
    // TODO: Optimize to reuse vertices
    public void AddTriangle(Vector3 v1, Vector3 v2, Vector3 v3)
    {
        _vertices.AddRange(new [] { v1, v2, v3 });
        
        Triangle newTriangle = new Triangle(v1, v2, v3);
        triangles.Add(newTriangle);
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
        
        Debug.Log("Mesh Finalized, _vertices: " + _vertices.Count);
        Debug.Log("Mesh Finalized, triangles: " + triangles.Count);
    }
    
    // COMPUTE SHADERS //
    
    public struct Triangle
    {
        public Vector3 _vertex1;
        public Vector3 _vertex2;
        public Vector3 _vertex3;

        public Triangle(Vector3 v1, Vector3 v2, Vector3 v3)
        {
            _vertex1 = v1;
            _vertex2 = v2;
            _vertex3 = v3;
        }
    }

    public List<Triangle> triangles = new List<Triangle>();

    public struct TriangleGrid //separates triangles into a grid for better practice
    {
        public Vector3 center;
        public float size;
        public List<Triangle> containedTriangles;
    }
    
    
    public List<TriangleGrid> triangleGrids = new List<TriangleGrid>();
    public int numGridCubes = 16; //needs to be multiple of 4 to be cube

    private void CreateTriangeGrid()
    {
        float minX = 0;
        float max; //get min and max area bounds

        //float cubeRadius = (max - minX) / numGridCubes;

        //iterate from min to max, creating proper amount of grid cubes that encompass the whole area
        //add triangles to newly created grid cubes
    }
}
