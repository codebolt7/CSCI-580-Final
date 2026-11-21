using System;
using System.Numerics;
using NaughtyAttributes;
using UnityEditor.PackageManager.UI;
using UnityEngine;
using Vector3 = UnityEngine.Vector3;

public class MarchingCubes : MonoBehaviour
{
    public Vector3Int GridSize = new Vector3Int(8, 8, 8);
    public MeshMaker MeshMaker;
    
    [ReadOnly] public float[,,] _samplePoints;
    [Range(0, 1)] public float VisibilityThreshold = 0.5f;

    public class SamplePoint
    {
        public float meshValue;

        public SamplePoint()
        {
            meshValue = 0.0f;
        }
    }
    
    // Triangulation Table from https://gist.github.com/dwilliamson/c041e3454a713e58baf6e4f8e5fffecd
    private Vector3Int[] vertexPositions = new Vector3Int[]
    {
        new Vector3Int(0, 0, 0), new Vector3Int(1, 0, 0), new Vector3Int(0, 1, 0), new Vector3Int(1, 1, 0),
        new Vector3Int(0, 0, 1), new Vector3Int(1, 0, 1), new Vector3Int(0, 1, 1), new Vector3Int(1, 1, 1),
    };

    private Vector2Int[] edges = new Vector2Int[]
    {
        new Vector2Int(0, 1), new Vector2Int(1, 3), new Vector2Int(3, 2), 
        new Vector2Int(2, 0), new Vector2Int(4, 5), new Vector2Int(5, 7), 
        new Vector2Int(7, 6), new Vector2Int(6, 4), new Vector2Int(0, 4), 
        new Vector2Int(1, 5), new Vector2Int(3, 7), new Vector2Int(2, 6), 
    };
    
    
    void Start()
    {
        CreateGrid();
    }

    public void CreateGrid()
    {
        _samplePoints = new float[GridSize.x + 1, GridSize.y + 1, GridSize.z + 1];
        
        for (int x = 0; x < _samplePoints.GetLength(0); x++)
        {
            for (int y = 0; y < _samplePoints.GetLength(1); y++)
            {
                for (int z = 0; z < _samplePoints.GetLength(2); z++)
                {
                    _samplePoints[x, y, z] = Get3DNoise(x, y, z);
                }
            }
        }
    }
    
    private float Get3DNoise(int x, int y, int z)
    {
        float a = (float)x / _samplePoints.GetLength(0);
        float b = (float)y / _samplePoints.GetLength(1);
        float c = (float)z / _samplePoints.GetLength(2);
        
        float value = Mathf.PerlinNoise(a, b) + Mathf.PerlinNoise(a, c) + Mathf.PerlinNoise(b, c);
        return value / 3;
    }

    public void MarchCube(int x, int y, int z)
    {
        GetCubeValues(x, y, z, out float[] values, out Vector3[] positions);
        int triangulationIndex = 0;
	    
        for (int v = 0; v < values.Length; v++)
        {
            if (values[v] >= VisibilityThreshold)
            {
                triangulationIndex += (int)Mathf.Pow(2, v);

                float t = Mathf.InverseLerp(VisibilityThreshold, 1.0f, values[v]);
                Gizmos.color = Color.Lerp(Color.black, Color.white, t);
                Gizmos.DrawSphere(positions[v], 0.1f);
            }
            else
            {
                Gizmos.color = Color.black;
                Gizmos.DrawWireSphere(positions[v], 0.1f);
            }
        }
		
        List<int> triangulation = TriangleTable[triangulationIndex];
        for (int i = 0; i < triangulation.Count; i += 3)
        {
            if (triangulation[i] < 0) break;
			
            Gizmos.color = new Color(0, 1, 0, 0.25f);
            Vector3 pointA = GetPointFromEdge(triangulation[i]);
            Vector3 pointB = GetPointFromEdge(triangulation[i + 1]);
            Vector3 pointC = GetPointFromEdge(triangulation[i + 2]);
			
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(pointA, 0.025f);
            Gizmos.DrawWireSphere(pointB, 0.025f);
            Gizmos.DrawWireSphere(pointC, 0.025f);

            Gizmos.DrawLine(pointA, pointB);
            Gizmos.DrawLine(pointB, pointC);
            Gizmos.DrawLine(pointC, pointA);
        }
    }

    private void GetCubeValues(int x, int y, int z, out float[] values, out Vector3[] positions)
    {
        values = new float[8];
        positions = new Vector3[8];
        for (int i = 0; i < values.Length; i++)
        {
            positions[i] = new Vector3(x + vertexPositions[i].x, y + vertexPositions[i].y, z + vertexPositions[i].z);
            values[i] = _samplePoints[(int)positions[i].x, (int)positions[i].y, (int)positions[i].z];
        }
    }

    private Vector3 GetPointFromEdge(int edge)
    {
        int p0 = edges[edge].x;
        int p1 = edges[edge].y;
	    
        Gizmos.DrawLine(vertexPositions[p0], vertexPositions[p1]);
	    
        Vector3 pointA = vertexPositions[p0];
        Vector3 pointB = vertexPositions[p1];
        
        // TODO: Figure out how to get values back
        float valueA = 0;// Verticies[p0];
        float valueB = 1;// Verticies[p1];

        float t = (valueA + valueB) / 2;
        if (valueA < valueB)
        {
            t = 1.0f - t;
        }
	    
        return Vector3.Lerp(pointA, pointB, t);
    }

    void OnDrawGizmos()
    {
        if (_samplePoints == null)
        {
            CreateGrid();
        }
        
        Gizmos.color = Color.white;
        for (int x = 0; x < _samplePoints.GetLength(0); x++)
        {
            for (int y = 0; y < _samplePoints.GetLength(1); y++)
            {
                for (int z = 0; z < _samplePoints.GetLength(2); z++)
                {
                    float v = _samplePoints[x, y, z];
                    if (v > VisibilityThreshold)
                    {
                        Gizmos.color = Color.Lerp(Color.black, Color.white, v);
                        Gizmos.DrawSphere(new Vector3(x, y, z), 0.1f);
                    }
                }
            }
        }
    }
}
