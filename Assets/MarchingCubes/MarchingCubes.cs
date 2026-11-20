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

    class Voxel
    {
        // Constants from https://gameidea.org/2023/12/12/marching-cubes-algorithm/

        private static readonly Vector2Int[] Edges = new Vector2Int[] {
            new Vector2Int(0, 1), new Vector2Int(1, 2), new Vector2Int(2, 3),
            new Vector2Int(3, 0), new Vector2Int(4, 5), new Vector2Int(5, 6),
            new Vector2Int(6, 7), new Vector2Int(7, 4), new Vector2Int(0, 4),
            new Vector2Int(1, 5), new Vector2Int(2, 6), new Vector2Int(3, 7),
        };

        private static readonly Vector3Int[] Points = new Vector3Int[] {
            new Vector3Int(0, 0, 0), new Vector3Int(0, 0, 1),
            new Vector3Int(1, 0, 1), new Vector3Int(1, 0, 0),
            new Vector3Int(0, 1, 0), new Vector3Int(0, 1, 1),
            new Vector3Int(1, 1, 1), new Vector3Int(1, 1, 0),
        };
    }
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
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
