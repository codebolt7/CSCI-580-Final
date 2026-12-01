using System.Security.Cryptography;
using NaughtyAttributes;
using UnityEngine;

public class TerrainGenerator : MonoBehaviour
{
    public int gridSize = 48;
    public int seed = -1;

    private float xOffset;
    private float zOffset;

    [SerializeField] float noiseScale = 0.03f;
    [SerializeField] float heightMultiplier = 7;
    
    [Button]
    private void GenerateAndLoadTerrain()
    {
        var randomness = new System.Random();
        
        if (seed != -1) //nonrandom seed
        {
            randomness = new System.Random(seed);
        }

        xOffset = (float)(randomness.NextDouble() * 10000);
        zOffset = (float)(randomness.NextDouble() * 10000);

        MarchingCubes marchingCubes = FindAnyObjectByType<MarchingCubes>(); //assumes 1 marchingCubes per scene

        float[,,] terrainGrid = new float[gridSize + 1, gridSize + 1, gridSize + 1];

        marchingCubes.GridSize = new Vector3Int(gridSize, gridSize, gridSize);

        for (int z = 0; z <= gridSize; z++)
        {
            for (int x = 0; x <= gridSize; x++)
            {
                float yPos = Mathf.PerlinNoise((x + xOffset) * noiseScale, (z + zOffset) * noiseScale) *
                             heightMultiplier;

                for (int y = 0; y <= gridSize; y++)
                {
                    terrainGrid[x, y, z] = yPos - y;
                }
            }
        }

        marchingCubes.SetSamplePointGrid(terrainGrid);
    }

}
