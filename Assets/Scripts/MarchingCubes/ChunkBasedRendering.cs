using UnityEngine;

public class ChunkBasedRendering : MonoBehaviour
{
    public GameObject chunkPrefab;
    
    public int chunkSize = 16;
    public int chunksInXDirection = 4;
    public int chunksInYDirection = 1;
    public int chunksInZDirection = 4;

    public Chunk[] chunksList;
    
    public struct Chunk
    {
        private Vector3Int chunkCoordinates; //what chunk it is relative to the others
        private GameObject chunkObject;
        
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

    private void CreateChunks()
    {
        int i = 0;
        for (int x = 0; x < chunksInXDirection; x++)
        {
            for (int y = 0; y < chunksInYDirection; y++)
            {
                for (int z = 0; z < chunksInZDirection; z++)
                {
                    GameObject chunkObject = Instantiate(chunkPrefab, this.transform);
                    chunkObject.transform.position = new Vector3(x * chunkSize, y * chunkSize, z * chunkSize);
                    chunksList[i] = new Chunk(new Vector3Int(x, y, z), chunkObject);
                    i++;
                }
            }
        }
    }
}
