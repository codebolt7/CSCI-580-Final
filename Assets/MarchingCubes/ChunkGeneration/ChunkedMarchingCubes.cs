using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NaughtyAttributes;
using Unity.VisualScripting;
using UnityEngine;

public class ChunkedMarchingCubes : MonoBehaviour
{
    [Header("Parameters")]
    public Vector3Int ChunkSize = new Vector3Int(16, 16, 16);

    [Range(0, 1)] public float VisibilityThreshold = 0.5f;
    [SerializeField] private float updateFrequency = 0.5f;
    
    [Header("References")]
    [SerializeField] private GameObject chunkPrefab;
    
    [Header("Read Only")]
    [SerializeField, ReadOnly] private float[,,] _samplePoints;
    
    // Arrays
    public Dictionary<Vector3Int, Chunk> _chunks = new();
    public Dictionary<Vector3Int, float[,,]> _samples = new();
    private HashSet<Vector3Int> _queuedToChange = new();

    private const float MAX_CUBE_DIST = 1.73205080757f;
    
    private bool _updatingMeshes;
    private float _updateTimer = 0.0f;

    public ChunkTerrainGeneration MyChunkTerrainGeneration;

    public Vector3 WorldUpperBound; 
    public Vector3 WorldLowerBound;

    [SerializeField] private float humidityRate = 1.0f;


    private void Start()
    {
        MyChunkTerrainGeneration = GetComponent<ChunkTerrainGeneration>();

        WorldUpperBound = MyChunkTerrainGeneration.WorldSize + MyChunkTerrainGeneration.transform.position;
        WorldLowerBound = MyChunkTerrainGeneration.WorldSize - MyChunkTerrainGeneration.transform.position;
    }

    public float[,,] GetChunkSamplePoints(Vector3Int chunkIndex)
    {
        return _samples[chunkIndex];
    }
    
    public void AddToSamplePoint(Vector3Int sampleIndex, float addend)
    {
        if (!IsInBound3D(sampleIndex, _samplePoints))
        {
            return;
        }

        float value = Mathf.Clamp(_samplePoints[sampleIndex.x, sampleIndex.y, sampleIndex.z] + addend, 0, 1);
        _samplePoints[sampleIndex.x, sampleIndex.y, sampleIndex.z] = value;

        List<Vector3Int> affectedChunkIndices = SetChunkedSamples(sampleIndex, value);
        _queuedToChange.UnionWith(affectedChunkIndices);
    }
    
    public void AddToSamplePoint(int x, int y, int z, float addend)
    {
        AddToSamplePoint(new Vector3Int(x, y, z), addend);
    }
    
    public void Initalize(float[,,] samplePoints)
    {
        _samplePoints = samplePoints;
        _samples.Clear();
        
        _queuedToChange.Clear();
        foreach (var chunk in _chunks.Values)
        {
            if (Application.isEditor)
            {
                DestroyImmediate(chunk.gameObject);
            }
            else
            {
                Destroy(chunk.gameObject);
            }
        }
        _chunks.Clear();
        
        Vector3Int maxChunks = new(
            Mathf.CeilToInt((samplePoints.GetLength(0) - 1) / (float)ChunkSize.x),
            Mathf.CeilToInt((samplePoints.GetLength(1) - 1) / (float)ChunkSize.y),
            Mathf.CeilToInt((samplePoints.GetLength(2) - 1) / (float)ChunkSize.z)
        );
        
        for (int x = 0; x < maxChunks.x; x++)
        {
            for (int y = 0; y < maxChunks.y; y++)
            {
                for (int z = 0; z < maxChunks.z; z++)
                {
                    Vector3Int index = new(x, y, z);
                    AssignChunkSamplePoints(index, samplePoints);
                    CreateChunk(index);
                }
            }
        }
    }
	
    /// <summary>
    /// Adds to the sample points surrounding this object
    /// </summary>
    /// <param name="position">Position in between the sample points</param>
    /// <param name="value">Total value that will be added onto the sample points</param>
    public void AddToCube(Vector3 position, float value)
    {
	    Vector3Int[] points =
	    {
		    GetRoundedSamplePoint(position, new Vector3Int(0, 0, 0)), GetRoundedSamplePoint(position, new Vector3Int(1, 0, 0)),
		    GetRoundedSamplePoint(position, new Vector3Int(0, 1, 0)), GetRoundedSamplePoint(position, new Vector3Int(1, 1, 0)),
		    GetRoundedSamplePoint(position, new Vector3Int(0, 0, 1)), GetRoundedSamplePoint(position, new Vector3Int(1, 0, 1)),
		    GetRoundedSamplePoint(position, new Vector3Int(0, 1, 1)), GetRoundedSamplePoint(position, new Vector3Int(1, 1, 1)),
	    };
	    
	    foreach (Vector3Int point in points)
	    {
		    if (point.x < 0f || point.y < 0f || point.z < 0f || point.x > _samplePoints.GetLength(0) || 
                point.y > _samplePoints.GetLength(1) || point.z > _samplePoints.GetLength(2))
			    continue;
            
		    float distance = (position - (Vector3)point).magnitude;
		    float influence = Mathf.InverseLerp(MAX_CUBE_DIST, 0, distance);

            AddToSamplePoint(point, value * influence);
	    }
    }

    private Vector3Int GetRoundedSamplePoint(Vector3 position, Vector3Int roundIndex)
    {
	    int x = roundIndex.x <= 0 ? Mathf.FloorToInt(position.x) : Mathf.CeilToInt(position.x);
	    int y = roundIndex.y <= 0 ? Mathf.FloorToInt(position.y) : Mathf.CeilToInt(position.y);
	    int z = roundIndex.z <= 0 ? Mathf.FloorToInt(position.z) : Mathf.CeilToInt(position.z);
	    
	    // In the case where one of the values are already an integer, the same value would return twice,
	    // so this is help prevent that by rejecting the ceiling value
	    if (roundIndex.x > 0 && Mathf.FloorToInt(position.x) == Mathf.CeilToInt(position.x))
	    {
		    x = -1;
	    }
	    if (roundIndex.y > 0 && Mathf.FloorToInt(position.y) == Mathf.CeilToInt(position.y))
	    {
		    y = -1;
	    }
	    if (roundIndex.z > 0 && Mathf.FloorToInt(position.z) == Mathf.CeilToInt(position.z))
	    {
		    z = -1;
	    }
	    
	    return new Vector3Int(x, y, z);
    }

    private void CreateChunk(Vector3Int index)
    {
        Chunk chunk = Instantiate(chunkPrefab, transform).GetComponent<Chunk>();
        chunk.Initalize(this, index);
        _chunks.Add(index, chunk);
    }

    private void AssignChunkSamplePoints(Vector3Int index, float[,,] samplePoints)
    {
        float[,,] samples = new float[ChunkSize.x + 1, ChunkSize.y + 1, ChunkSize.z + 1];

        int offsetX = index.x * ChunkSize.x;
        int offsetY = index.y * ChunkSize.y;
        int offsetZ = index.z * ChunkSize.z;
        
        for (int x = 0; x < ChunkSize.x + 1; x++)
        {
            if (x + offsetX >= samplePoints.GetLength(0)) break;
            
            for (int y = 0; y < ChunkSize.y + 1; y++)
            {
                if (y + offsetY >= samplePoints.GetLength(1)) break;
                
                for (int z = 0; z < ChunkSize.z + 1; z++)
                {
                    if (z + offsetZ >= samplePoints.GetLength(2)) break;
                    
                    samples[x, y, z] = samplePoints[x + offsetX, y + offsetY, z + offsetZ];
                }
            }
        }

        _samples.Add(index, samples);
    }

    private IEnumerator UpdateChunks()
    {
        _updatingMeshes = true;
        
        var queue = _queuedToChange.ToList();
        _queuedToChange.Clear();
        
        foreach (var chunkIndex in queue)
        {
            _chunks[chunkIndex].UpdateMesh();
            yield return null;
        }
        
        _updatingMeshes = false;
    }
    
    private bool IsInBound3D<T>(Vector3Int indices, T[,,] array)
    {
        return IsInBound3D(indices.x, indices.y, indices.z, array);
    }
    
    private bool IsInBound3D<T>(int x, int y, int z, T[,,] array)
    {
        if (x < 0 || y < 0 || z < 0 ||
            x >= array.GetLength(0) ||
            y >= array.GetLength(1) ||
            z >= array.GetLength(2))
            return false;

        return true;
    }

    private List<Vector3Int> SetChunkedSamples(Vector3Int point, float value)
    {
        List<Vector3Int> chunkIndices = new List<Vector3Int>();
        
        Vector3Int primaryIndex = new Vector3Int(point.x / ChunkSize.x, point.y / ChunkSize.y, point.z / ChunkSize.z);
        if (!_samples.ContainsKey(primaryIndex))
        {
            return new List<Vector3Int>();
        }

        Vector3Int chunkPoint = new Vector3Int(point.x % ChunkSize.x, point.y % ChunkSize.y, point.z % ChunkSize.z);
        _samples[primaryIndex][chunkPoint.x, chunkPoint.y, chunkPoint.z] = value;
        
        chunkIndices.Add(primaryIndex);
        
        
        if (chunkPoint.x == 0)
        {
            SetNeighboringChunkSamples(chunkIndices, Vector3Int.left, chunkPoint, value);
        }
        if (chunkPoint.y == 0)
        {
            SetNeighboringChunkSamples(chunkIndices, Vector3Int.down, chunkPoint, value);
        }
        if (chunkPoint.z == 0)
        {
            SetNeighboringChunkSamples(chunkIndices, Vector3Int.back, chunkPoint, value);
        }

        return chunkIndices;
    }


    private void SetNeighboringChunkSamples(List<Vector3Int> indices, Vector3Int offset, Vector3Int point, float value)
    {
        List<Vector3Int> originalIndices = indices.ToList();
        foreach (Vector3Int index in originalIndices)
        {
            if (!_chunks.ContainsKey(index + offset)) continue; // Check if Chunk exists
            
            indices.Add(index + offset);
            float[,,] samples = _samples[index + offset];
            if (offset.x != 0)
                samples[ChunkSize.x, point.y, point.z] = value;
            else if (offset.y != 0)
                samples[point.x, ChunkSize.y, point.z] = value;
            else if (offset.z != 0)
                samples[point.x, point.y, ChunkSize.z] = value;
        }
    }
    
    
    void Update()
    {
        _updateTimer -= Time.deltaTime;
        if (_updateTimer <= 0f && !_updatingMeshes)
        {
            StartCoroutine(UpdateChunks());
            _updateTimer = updateFrequency;
        }
    }

    public void AddHumidity(Vector3 position, float amount)
    {
        float humidityValue = humidityRate * Mathf.Abs(amount) * 100 * Time.deltaTime;
        int x = Mathf.RoundToInt(position.x);
        int y = Mathf.RoundToInt(position.y);
        int z = Mathf.RoundToInt(position.z);
        MyChunkTerrainGeneration.Humidity[x, y, z] += (humidityValue);
        Debug.Log("humidityValue: " + humidityValue + " at position: " + position + "current value" + MyChunkTerrainGeneration.Humidity[x, y, z]);
        for (int i = 0; i<5; i++)
        {
            for(int j = 0; j < 5; j++)
            {
              for(int k = 0; k < 5; k++)
                {
                    int newX = x + i;
                    int newY = y + j;
                    int newZ = z + k;
                    if(newX < 0 || newY < 0 || newZ < 0 || newX >= MyChunkTerrainGeneration.WorldSize.x ||
                        newY >= MyChunkTerrainGeneration.WorldSize.y || newZ >= MyChunkTerrainGeneration.WorldSize.z)
                    {
                        continue;
                    }
                    MyChunkTerrainGeneration.Humidity[newX, newY, newZ] += (humidityValue);
                }
            }
        }
    }
}
