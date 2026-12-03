using System;
using UnityEngine;
using NaughtyAttributes;
using Random = UnityEngine.Random;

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
    [SerializeField] bool isUsingMyShader = true;
    //humidity texture
    [SerializeField] Material terrainMaterial;
    private Texture3D humidityTexture;
    float[] humidityValues;


    void Start()
    {
        humidityValues = new float[(WorldSize.x + 1) * (WorldSize.y + 1) * (WorldSize.z + 1)];
        GenerateAndLoadTerrain();

        UIManager.Instance.OnRegenerate += GenerateAndLoadTerrain;
    }
    
    [Button]
    public void GenerateAndLoadTerrain()
    {
        var randomness = new System.Random(
            seed == -1 ? Random.Range(Int32.MinValue, Int32.MaxValue) : seed);

        xOffset = (float)(randomness.NextDouble() * 10000);
        zOffset = (float)(randomness.NextDouble() * 10000);

        _marchingCubes = this.GetComponent<ChunkedMarchingCubes>();

        float[,,] terrainSamples = new float[WorldSize.x + 1, WorldSize.y + 1, WorldSize.z + 1];
        Humidity = new float[WorldSize.x + 1, WorldSize.y + 1, WorldSize.z + 1];

        for (int z = 1; z < WorldSize.z; z++)
        {
            for (int x = 1; x < WorldSize.x; x++)
            {
                float yPos = Mathf.PerlinNoise((chunkOffset.x + x + xOffset) * noiseScale, (chunkOffset.z + z + zOffset) * noiseScale) * heightMultiplier;
                yPos += Mathf.PerlinNoise((chunkOffset.x + x + xOffset) * noiseScale * 4f, (chunkOffset.z + z + zOffset) * noiseScale * 4f) * heightMultiplier * 0.25f;
                float humidity = Mathf.PerlinNoise((chunkOffset.x + x + xOffset * 2) * noiseScale, (chunkOffset.z + z + zOffset * 2) * noiseScale) * heightMultiplier;
                
                for (int y = 1; y <= WorldSize.y; y++)
                {
                    terrainSamples[x, y, z] = Mathf.Clamp01(0.5f + yPos - (y + chunkOffset.y));
                    Humidity[x, y, z] = humidity;
                }
            }
        }

        _marchingCubes.Initalize(terrainSamples);
        if(isUsingMyShader)
        {
            InitializeHumidity();
        }
    }

    private void InitializeHumidity()
    {
        //create a texture from humdiity grid
        int width = Humidity.GetLength(0);
        int height = Humidity.GetLength(1);
        int depth = Humidity.GetLength(2);

        if (humidityTexture) Destroy(humidityTexture);

        humidityTexture = new Texture3D(width, height, depth, TextureFormat.RFloat, false);
        humidityTexture.wrapMode = TextureWrapMode.Clamp;
        humidityTexture.filterMode = FilterMode.Bilinear;

        for (int z = 0; z < depth; z++)
        {
            int zOffset = z * width * height;
            for (int y = 0; y < height; y++)
            {
                int yOffset = y * width;
                for (int x = 0; x < width; x++)
                {
                    humidityValues[x + yOffset + zOffset] = Humidity[x, y, z];
                }
            }
        }

        humidityTexture.SetPixelData(humidityValues, 0);
        humidityTexture.Apply();

        terrainMaterial.SetTexture("_HumidityTexture", humidityTexture);
        terrainMaterial.SetVector("_HumidityTextureSize", new Vector4(width, height, depth, 0));
    }

    private void Update()
    {
        //update humidity texture every frame
        //particles update array "Humidity" which gets uploaded to texture, which shader reads
        if (humidityTexture && isUsingMyShader)
        {
            int width = Humidity.GetLength(0);
            int height = Humidity.GetLength(1);
            int depth = Humidity.GetLength(2);

            for (int z = 0; z < depth; z++)
            {
                int zOffset = z * width * height;
                for (int y = 0; y < height; y++)
                {
                    int yOffset = y * width;
                    for (int x = 0; x < width; x++)
                    {
                        humidityValues[x + yOffset + zOffset] = Humidity[x, y, z];
                    }
                }
            }
            humidityTexture.SetPixelData(humidityValues, 0);
            humidityTexture.Apply();
        }
    }
}
