using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NaughtyAttributes;
using Unity.VisualScripting;
using UnityEngine;

public class MarchingCubesChunksManager : MonoBehaviour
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
    private Dictionary<Vector3Int, Chunk> _chunks = new();
    private Dictionary<Vector3Int, float[,,]> _samples = new();
    private HashSet<Vector3Int> _queuedToChange = new();
    
    private bool _updatingMeshes;
    private float _updateTimer = 0.0f;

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

        _samplePoints[sampleIndex.x, sampleIndex.y, sampleIndex.z] = 
            Mathf.Clamp(_samplePoints[sampleIndex.x, sampleIndex.y, sampleIndex.z] + addend, 0, 1);

        List<Vector3Int> affectedIndices = GetAffectedIndices(sampleIndex);
        _queuedToChange.UnionWith(affectedIndices);
    }
    
    public void AddToSamplePoint(int x, int y, int z, float addend)
    {
        AddToSamplePoint(new Vector3Int(x, y, z), addend);
    }
    
    public void Initalize(float[,,] samplePoints)
    {
        _samplePoints = samplePoints;
        _queuedToChange.Clear();
        _chunks.Clear();
        
        Vector3Int maxChunks = new(
            Mathf.CeilToInt(samplePoints.GetLength(0) / (float)ChunkSize.x),
            Mathf.CeilToInt(samplePoints.GetLength(1) / (float)ChunkSize.y),
            Mathf.CeilToInt(samplePoints.GetLength(2) / (float)ChunkSize.z)
        );
        
        for (int x = 0; x < maxChunks.x; x++)
        {
            for (int y = 0; y < maxChunks.y; y++)
            {
                for (int z = 0; z < maxChunks.z; z++)
                {
                    Vector3Int index = new(x, y, z);
                    CreateChunk(index);
                    AssignChunkSamplePoints(index, samplePoints);
                }
            }
        }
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
            
            yield break;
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

    private List<Vector3Int> GetAffectedIndices(Vector3Int point)
    {
        List<Vector3Int> chunkIndices = new List<Vector3Int>();
        chunkIndices.Add(new Vector3Int(point.x / ChunkSize.x, point.y / ChunkSize.y, point.z / ChunkSize.z));
        if (point.x % ChunkSize.x == 0)
        {
            AddNeighboringChunkIndices(chunkIndices, Vector3Int.left);
        }
        if (point.y % ChunkSize.y == 0)
        {
            AddNeighboringChunkIndices(chunkIndices, Vector3Int.down);
        }
        if (point.z % ChunkSize.z == 0)
        {
            AddNeighboringChunkIndices(chunkIndices, Vector3Int.back);
        }

        return chunkIndices;
    }


    private void AddNeighboringChunkIndices(List<Vector3Int> indices, Vector3Int offset)
    {
        List<Vector3Int> originalIndices = indices.ToList();
        foreach (Vector3Int index in originalIndices)
        {
            indices.Add(index + offset);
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
}
