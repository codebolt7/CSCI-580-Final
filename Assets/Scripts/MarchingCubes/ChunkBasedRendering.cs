using System;
using NaughtyAttributes;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using Random = UnityEngine.Random;

public class ChunkBasedRendering : MonoBehaviour
{
    public GameObject chunkPrefab;
    
    public int chunkSize = 16;
    public int chunksInXDirection;
    public int chunksInYDirection;
    public int chunksInZDirection;

    public int seed = -1;

    private int finalSeed; //this is the seed passed into terrain generation

    public Chunk[] chunksList;
    
    public struct Chunk
    {
        private Vector3Int chunkCoordinates; //what chunk it is relative to the others
        public GameObject chunkObject;
        
        public Chunk(Vector3Int inputChunkCoordinates, GameObject inputChunkObject)
        {
            chunkCoordinates = inputChunkCoordinates;
            chunkObject = inputChunkObject;
        }
    }
    
    void Start()
    {
        chunksList = new Chunk[chunksInXDirection * chunksInYDirection * chunksInZDirection];

        CreateChunks();
    }

    [Button]
    private void RegenerateChunks()
    {
        ClearChunks();
        CreateChunks();
    }

    private void CreateChunks()
    {
        if (seed == -1) //random seed
        {
            finalSeed = Random.Range(Int32.MinValue, Int32.MaxValue);
        }
        else
        {
            finalSeed = seed;
        }
        
        int i = 0;
        for (int x = 0; x < chunksInXDirection; x++)
        {
            for (int y = 0; y < chunksInYDirection; y++)
            {
                for (int z = 0; z < chunksInZDirection; z++)
                {
                    GameObject chunkObject = Instantiate(chunkPrefab, this.transform);

                    TerrainGenerator terrainGenerator = chunkObject.GetComponent<TerrainGenerator>();
                    terrainGenerator.gridSize = chunkSize;
                    terrainGenerator.seed = finalSeed;
                    terrainGenerator.chunkOffset = new Vector3(chunkSize * x, chunkSize * y, chunkSize * z);
                    
                    chunkObject.GetComponent<MarchingCubes>().StartMarchingCube();
                    chunkObject.transform.position = new Vector3(x * chunkSize, y * chunkSize, z * chunkSize);
                    chunksList[i] = new Chunk(new Vector3Int(x, y, z), chunkObject);
                    i++;
                }
            }
        }
    }

    private void ClearChunks()
    {
        for (int i = 0; i < chunksList.Length; i++)
        {
            Destroy(chunksList[i].chunkObject);
        } 
        
        Array.Clear(chunksList, 0, chunksList.Length);
        
        chunksList = new Chunk[chunksInXDirection * chunksInYDirection * chunksInZDirection];
    }
}
