using System.Numerics;
using UnityEditor.PackageManager.UI;
using UnityEngine;

public class MarchingCubes : MonoBehaviour
{
    public Vector3Int GridSize = new Vector3Int(8, 8, 8);
    public MeshMaker MeshMaker;
    
    private SamplePoints[,,] _samplePoints;

    class SamplePoints
    {
        private float meshValue;

        public SamplePoints()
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
        
    }

    public void CreateGrid()
    {
        _samplePoints = new SamplePoints[GridSize.x + 1, GridSize.y + 1, GridSize.z + 1];
    }
    
    
}
