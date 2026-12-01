using System;
using UnityEngine;
using NaughtyAttributes;

public class ChunkTerrainGeneration : MonoBehaviour
{
    public Vector3Int WorldSize = new(16, 16, 16);
    public int seed = -1;

    public Vector3 chunkOffset;

    private float xOffset;
    private float zOffset;

    [SerializeField] float noiseScale = 0.03f;
    [SerializeField] float heightMultiplier = 7;
    [SerializeField] ChunkedMarchingCubes _marchingCubes;

    [NonSerialized] public float[,,] Humidity;

    void Start()
    {
        GenerateAndLoadTerrain();
    }
    
    [Button]
    public void GenerateAndLoadTerrain()
    {
        var randomness = new System.Random(seed);

        xOffset = (float)(randomness.NextDouble() * 10000);
        zOffset = (float)(randomness.NextDouble() * 10000);

        _marchingCubes = this.GetComponent<ChunkedMarchingCubes>();

        float[,,] terrainSamples = new float[WorldSize.x + 1, WorldSize.y + 1, WorldSize.z + 1];
        Humidity = new float[WorldSize.x + 1, WorldSize.y + 1, WorldSize.z + 1];

        for (int z = 0; z <= WorldSize.z; z++)
        {
            for (int x = 0; x <= WorldSize.x; x++)
            {
                float yPos = Mathf.PerlinNoise((chunkOffset.x + x + xOffset) * noiseScale, (chunkOffset.z + z + zOffset) * noiseScale) * heightMultiplier;
                float humidity = Mathf.PerlinNoise((chunkOffset.x + x + xOffset * 2) * noiseScale, (chunkOffset.z + z + zOffset * 2) * noiseScale) * heightMultiplier;
                
                for (int y = 0; y <= WorldSize.y; y++)
                {
                    terrainSamples[x, y, z] = yPos - (y + chunkOffset.y);
                    Humidity[x, y, z] = humidity;
                }
            }
        }

        _marchingCubes.Initalize(terrainSamples);
    }
}
