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

        int xWrapCount = 0;
        int yWrapCount = 0;
        int zWrapCount = 0;
        
        for (int x = 0; x < chunksInXDirection; x++)
        {
            int newX;
            
            if (x % 2 == 0)
            {
                newX = -xWrapCount;
                xWrapCount++;
            }
            else
            {
                newX = xWrapCount;
            }

            yWrapCount = 0;
            
            for (int y = 0; y < chunksInYDirection; y++)
            {
                int newY;
            
                if (y % 2 == 0)
                {
                    newY = -yWrapCount;
                    yWrapCount++;
                }
                else
                {
                    newY = yWrapCount;
                }

                zWrapCount = 0;
                
                for (int z = 0; z < chunksInZDirection; z++)
                {
                    
                    int newZ;
            
                    if (z % 2 == 0)
                    {
                        newZ = -zWrapCount;
                        zWrapCount++;
                    }
                    else
                    {
                        newZ = zWrapCount;
                    }
                    
                    GameObject chunkObject = Instantiate(chunkPrefab, this.transform);

                    TerrainGenerator terrainGenerator = chunkObject.GetComponent<TerrainGenerator>();
                    terrainGenerator.gridSize = chunkSize;
                    terrainGenerator.seed = finalSeed;
                    terrainGenerator.chunkOffset = new Vector3(chunkSize * newX, chunkSize * newY, chunkSize * newZ);
                    
                    chunkObject.GetComponent<MarchingCubes>().StartMarchingCube();
                    chunkObject.transform.position = new Vector3(newX * chunkSize, newY * chunkSize, newZ * chunkSize);
                    chunksList[i] = new Chunk(new Vector3Int(newX, newY, newZ), chunkObject);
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
