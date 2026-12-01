using System;
using System.Numerics;
using NaughtyAttributes;
using UnityEditor.PackageManager.UI;
using UnityEngine;
using Vector3 = UnityEngine.Vector3;
using System.Collections.Generic;

public class MarchingCubes : MonoBehaviour
{
    public Vector3Int GridSize = new Vector3Int(8, 8, 8);
    public MeshMaker MeshMaker;
    [SerializeField] private bool CreateTemplateOnStart = false;
    
    [ReadOnly] public float[,,] _samplePoints;
    [Range(0, 1)] public float VisibilityThreshold = 0.5f;
    [SerializeField] private float UpdateFrequency;
    
    [Header("Debug Gizmos")] 
    [SerializeField] private bool showGizmos = false;
    [SerializeField] private bool showHiddenSamples = false;
    [SerializeField] private bool showVisibleSamples = false;
    [SerializeField] private bool showGridLines = false;

    private const float MAX_CUBE_DIST = 1.44224957031f;

    private bool _samplesUpdated = false;
    private float _updateClock = 0f;
    
    public class SamplePoint
    {
        public float meshValue;

        public SamplePoint()
        {
            meshValue = 0.0f;
        }
    }
    
    // Triangulation Table from https://gist.github.com/dwilliamson/c041e3454a713e58baf6e4f8e5fffecd
    private static Vector3Int[] VertexPositions = new Vector3Int[]
    {
        new Vector3Int(0, 0, 0), new Vector3Int(1, 0, 0), new Vector3Int(0, 1, 0), new Vector3Int(1, 1, 0),
        new Vector3Int(0, 0, 1), new Vector3Int(1, 0, 1), new Vector3Int(0, 1, 1), new Vector3Int(1, 1, 1),
    };

    private static Vector2Int[] Edges = new Vector2Int[]
    {
        new Vector2Int(0, 1), new Vector2Int(1, 3), new Vector2Int(3, 2), 
        new Vector2Int(2, 0), new Vector2Int(4, 5), new Vector2Int(5, 7), 
        new Vector2Int(7, 6), new Vector2Int(6, 4), new Vector2Int(0, 4), 
        new Vector2Int(1, 5), new Vector2Int(3, 7), new Vector2Int(2, 6), 
    };
    
    private static List<int>[] TriangleTable = new List<int>[]
    {
	    new() { -1 },
		new() { 0, 3, 8, -1 },
		new() { 0, 9, 1, -1 },
		new() { 3, 8, 1, 1, 8, 9, -1 },
		new() { 2, 11, 3, -1 },
		new() { 8, 0, 11, 11, 0, 2, -1 },
		new() { 3, 2, 11, 1, 0, 9, -1 },
		new() { 11, 1, 2, 11, 9, 1, 11, 8, 9, -1 },
		new() { 1, 10, 2, -1 },
		new() { 0, 3, 8, 2, 1, 10, -1 },
		new() { 10, 2, 9, 9, 2, 0, -1 },
		new() { 8, 2, 3, 8, 10, 2, 8, 9, 10, -1 },
		new() { 11, 3, 10, 10, 3, 1, -1 },
		new() { 10, 0, 1, 10, 8, 0, 10, 11, 8, -1 },
		new() { 9, 3, 0, 9, 11, 3, 9, 10, 11, -1 },
		new() { 8, 9, 11, 11, 9, 10, -1 },
		new() { 4, 8, 7, -1 },
		new() { 7, 4, 3, 3, 4, 0, -1 },
		new() { 4, 8, 7, 0, 9, 1, -1 },
		new() { 1, 4, 9, 1, 7, 4, 1, 3, 7, -1 },
		new() { 8, 7, 4, 11, 3, 2, -1 },
		new() { 4, 11, 7, 4, 2, 11, 4, 0, 2, -1 },
		new() { 0, 9, 1, 8, 7, 4, 11, 3, 2, -1 },
		new() { 7, 4, 11, 11, 4, 2, 2, 4, 9, 2, 9, 1, -1 },
		new() { 4, 8, 7, 2, 1, 10, -1 },
		new() { 7, 4, 3, 3, 4, 0, 10, 2, 1, -1 },
		new() { 10, 2, 9, 9, 2, 0, 7, 4, 8, -1 },
		new() { 10, 2, 3, 10, 3, 4, 3, 7, 4, 9, 10, 4, -1 },
		new() { 1, 10, 3, 3, 10, 11, 4, 8, 7, -1 },
		new() { 10, 11, 1, 11, 7, 4, 1, 11, 4, 1, 4, 0, -1 },
		new() { 7, 4, 8, 9, 3, 0, 9, 11, 3, 9, 10, 11, -1 },
		new() { 7, 4, 11, 4, 9, 11, 9, 10, 11, -1 },
		new() { 9, 4, 5, -1 },
		new() { 9, 4, 5, 8, 0, 3, -1 },
		new() { 4, 5, 0, 0, 5, 1, -1 },
		new() { 5, 8, 4, 5, 3, 8, 5, 1, 3, -1 },
		new() { 9, 4, 5, 11, 3, 2, -1 },
		new() { 2, 11, 0, 0, 11, 8, 5, 9, 4, -1 },
		new() { 4, 5, 0, 0, 5, 1, 11, 3, 2, -1 },
		new() { 5, 1, 4, 1, 2, 11, 4, 1, 11, 4, 11, 8, -1 },
		new() { 1, 10, 2, 5, 9, 4, -1 },
		new() { 9, 4, 5, 0, 3, 8, 2, 1, 10, -1 },
		new() { 2, 5, 10, 2, 4, 5, 2, 0, 4, -1 },
		new() { 10, 2, 5, 5, 2, 4, 4, 2, 3, 4, 3, 8, -1 },
		new() { 11, 3, 10, 10, 3, 1, 4, 5, 9, -1 },
		new() { 4, 5, 9, 10, 0, 1, 10, 8, 0, 10, 11, 8, -1 },
		new() { 11, 3, 0, 11, 0, 5, 0, 4, 5, 10, 11, 5, -1 },
		new() { 4, 5, 8, 5, 10, 8, 10, 11, 8, -1 },
		new() { 8, 7, 9, 9, 7, 5, -1 },
		new() { 3, 9, 0, 3, 5, 9, 3, 7, 5, -1 },
		new() { 7, 0, 8, 7, 1, 0, 7, 5, 1, -1 },
		new() { 7, 5, 3, 3, 5, 1, -1 },
		new() { 5, 9, 7, 7, 9, 8, 2, 11, 3, -1 },
		new() { 2, 11, 7, 2, 7, 9, 7, 5, 9, 0, 2, 9, -1 },
		new() { 2, 11, 3, 7, 0, 8, 7, 1, 0, 7, 5, 1, -1 },
		new() { 2, 11, 1, 11, 7, 1, 7, 5, 1, -1 },
		new() { 8, 7, 9, 9, 7, 5, 2, 1, 10, -1 },
		new() { 10, 2, 1, 3, 9, 0, 3, 5, 9, 3, 7, 5, -1 },
		new() { 7, 5, 8, 5, 10, 2, 8, 5, 2, 8, 2, 0, -1 },
		new() { 10, 2, 5, 2, 3, 5, 3, 7, 5, -1 },
		new() { 8, 7, 5, 8, 5, 9, 11, 3, 10, 3, 1, 10, -1 },
		new() { 5, 11, 7, 10, 11, 5, 1, 9, 0, -1 },
		new() { 11, 5, 10, 7, 5, 11, 8, 3, 0, -1 },
		new() { 5, 11, 7, 10, 11, 5, -1 },
		new() { 6, 7, 11, -1 },
		new() { 7, 11, 6, 3, 8, 0, -1 },
		new() { 6, 7, 11, 0, 9, 1, -1 },
		new() { 9, 1, 8, 8, 1, 3, 6, 7, 11, -1 },
		new() { 3, 2, 7, 7, 2, 6, -1 },
		new() { 0, 7, 8, 0, 6, 7, 0, 2, 6, -1 },
		new() { 6, 7, 2, 2, 7, 3, 9, 1, 0, -1 },
		new() { 6, 7, 8, 6, 8, 1, 8, 9, 1, 2, 6, 1, -1 },
		new() { 11, 6, 7, 10, 2, 1, -1 },
		new() { 3, 8, 0, 11, 6, 7, 10, 2, 1, -1 },
		new() { 0, 9, 2, 2, 9, 10, 7, 11, 6, -1 },
		new() { 6, 7, 11, 8, 2, 3, 8, 10, 2, 8, 9, 10, -1 },
		new() { 7, 10, 6, 7, 1, 10, 7, 3, 1, -1 },
		new() { 8, 0, 7, 7, 0, 6, 6, 0, 1, 6, 1, 10, -1 },
		new() { 7, 3, 6, 3, 0, 9, 6, 3, 9, 6, 9, 10, -1 },
		new() { 6, 7, 10, 7, 8, 10, 8, 9, 10, -1 },
		new() { 11, 6, 8, 8, 6, 4, -1 },
		new() { 6, 3, 11, 6, 0, 3, 6, 4, 0, -1 },
		new() { 11, 6, 8, 8, 6, 4, 1, 0, 9, -1 },
		new() { 1, 3, 9, 3, 11, 6, 9, 3, 6, 9, 6, 4, -1 },
		new() { 2, 8, 3, 2, 4, 8, 2, 6, 4, -1 },
		new() { 4, 0, 6, 6, 0, 2, -1 },
		new() { 9, 1, 0, 2, 8, 3, 2, 4, 8, 2, 6, 4, -1 },
		new() { 9, 1, 4, 1, 2, 4, 2, 6, 4, -1 },
		new() { 4, 8, 6, 6, 8, 11, 1, 10, 2, -1 },
		new() { 1, 10, 2, 6, 3, 11, 6, 0, 3, 6, 4, 0, -1 },
		new() { 11, 6, 4, 11, 4, 8, 10, 2, 9, 2, 0, 9, -1 },
		new() { 10, 4, 9, 6, 4, 10, 11, 2, 3, -1 },
		new() { 4, 8, 3, 4, 3, 10, 3, 1, 10, 6, 4, 10, -1 },
		new() { 1, 10, 0, 10, 6, 0, 6, 4, 0, -1 },
		new() { 4, 10, 6, 9, 10, 4, 0, 8, 3, -1 },
		new() { 4, 10, 6, 9, 10, 4, -1 },
		new() { 6, 7, 11, 4, 5, 9, -1 },
		new() { 4, 5, 9, 7, 11, 6, 3, 8, 0, -1 },
		new() { 1, 0, 5, 5, 0, 4, 11, 6, 7, -1 },
		new() { 11, 6, 7, 5, 8, 4, 5, 3, 8, 5, 1, 3, -1 },
		new() { 3, 2, 7, 7, 2, 6, 9, 4, 5, -1 },
		new() { 5, 9, 4, 0, 7, 8, 0, 6, 7, 0, 2, 6, -1 },
		new() { 3, 2, 6, 3, 6, 7, 1, 0, 5, 0, 4, 5, -1 },
		new() { 6, 1, 2, 5, 1, 6, 4, 7, 8, -1 },
		new() { 10, 2, 1, 6, 7, 11, 4, 5, 9, -1 },
		new() { 0, 3, 8, 4, 5, 9, 11, 6, 7, 10, 2, 1, -1 },
		new() { 7, 11, 6, 2, 5, 10, 2, 4, 5, 2, 0, 4, -1 },
		new() { 8, 4, 7, 5, 10, 6, 3, 11, 2, -1 },
		new() { 9, 4, 5, 7, 10, 6, 7, 1, 10, 7, 3, 1, -1 },
		new() { 10, 6, 5, 7, 8, 4, 1, 9, 0, -1 },
		new() { 4, 3, 0, 7, 3, 4, 6, 5, 10, -1 },
		new() { 10, 6, 5, 8, 4, 7, -1 },
		new() { 9, 6, 5, 9, 11, 6, 9, 8, 11, -1 },
		new() { 11, 6, 3, 3, 6, 0, 0, 6, 5, 0, 5, 9, -1 },
		new() { 11, 6, 5, 11, 5, 0, 5, 1, 0, 8, 11, 0, -1 },
		new() { 11, 6, 3, 6, 5, 3, 5, 1, 3, -1 },
		new() { 9, 8, 5, 8, 3, 2, 5, 8, 2, 5, 2, 6, -1 },
		new() { 5, 9, 6, 9, 0, 6, 0, 2, 6, -1 },
		new() { 1, 6, 5, 2, 6, 1, 3, 0, 8, -1 },
		new() { 1, 6, 5, 2, 6, 1, -1 },
		new() { 2, 1, 10, 9, 6, 5, 9, 11, 6, 9, 8, 11, -1 },
		new() { 9, 0, 1, 3, 11, 2, 5, 10, 6, -1 },
		new() { 11, 0, 8, 2, 0, 11, 10, 6, 5, -1 },
		new() { 3, 11, 2, 5, 10, 6, -1 },
		new() { 1, 8, 3, 9, 8, 1, 5, 10, 6, -1 },
		new() { 6, 5, 10, 0, 1, 9, -1 },
		new() { 8, 3, 0, 5, 10, 6, -1 },
		new() { 6, 5, 10, -1 },
		new() { 10, 5, 6, -1 },
		new() { 0, 3, 8, 6, 10, 5, -1 },
		new() { 10, 5, 6, 9, 1, 0, -1 },
		new() { 3, 8, 1, 1, 8, 9, 6, 10, 5, -1 },
		new() { 2, 11, 3, 6, 10, 5, -1 },
		new() { 8, 0, 11, 11, 0, 2, 5, 6, 10, -1 },
		new() { 1, 0, 9, 2, 11, 3, 6, 10, 5, -1 },
		new() { 5, 6, 10, 11, 1, 2, 11, 9, 1, 11, 8, 9, -1 },
		new() { 5, 6, 1, 1, 6, 2, -1 },
		new() { 5, 6, 1, 1, 6, 2, 8, 0, 3, -1 },
		new() { 6, 9, 5, 6, 0, 9, 6, 2, 0, -1 },
		new() { 6, 2, 5, 2, 3, 8, 5, 2, 8, 5, 8, 9, -1 },
		new() { 3, 6, 11, 3, 5, 6, 3, 1, 5, -1 },
		new() { 8, 0, 1, 8, 1, 6, 1, 5, 6, 11, 8, 6, -1 },
		new() { 11, 3, 6, 6, 3, 5, 5, 3, 0, 5, 0, 9, -1 },
		new() { 5, 6, 9, 6, 11, 9, 11, 8, 9, -1 },
		new() { 5, 6, 10, 7, 4, 8, -1 },
		new() { 0, 3, 4, 4, 3, 7, 10, 5, 6, -1 },
		new() { 5, 6, 10, 4, 8, 7, 0, 9, 1, -1 },
		new() { 6, 10, 5, 1, 4, 9, 1, 7, 4, 1, 3, 7, -1 },
		new() { 7, 4, 8, 6, 10, 5, 2, 11, 3, -1 },
		new() { 10, 5, 6, 4, 11, 7, 4, 2, 11, 4, 0, 2, -1 },
		new() { 4, 8, 7, 6, 10, 5, 3, 2, 11, 1, 0, 9, -1 },
		new() { 1, 2, 10, 11, 7, 6, 9, 5, 4, -1 },
		new() { 2, 1, 6, 6, 1, 5, 8, 7, 4, -1 },
		new() { 0, 3, 7, 0, 7, 4, 2, 1, 6, 1, 5, 6, -1 },
		new() { 8, 7, 4, 6, 9, 5, 6, 0, 9, 6, 2, 0, -1 },
		new() { 7, 2, 3, 6, 2, 7, 5, 4, 9, -1 },
		new() { 4, 8, 7, 3, 6, 11, 3, 5, 6, 3, 1, 5, -1 },
		new() { 5, 0, 1, 4, 0, 5, 7, 6, 11, -1 },
		new() { 9, 5, 4, 6, 11, 7, 0, 8, 3, -1 },
		new() { 11, 7, 6, 9, 5, 4, -1 },
		new() { 6, 10, 4, 4, 10, 9, -1 },
		new() { 6, 10, 4, 4, 10, 9, 3, 8, 0, -1 },
		new() { 0, 10, 1, 0, 6, 10, 0, 4, 6, -1 },
		new() { 6, 10, 1, 6, 1, 8, 1, 3, 8, 4, 6, 8, -1 },
		new() { 9, 4, 10, 10, 4, 6, 3, 2, 11, -1 },
		new() { 2, 11, 8, 2, 8, 0, 6, 10, 4, 10, 9, 4, -1 },
		new() { 11, 3, 2, 0, 10, 1, 0, 6, 10, 0, 4, 6, -1 },
		new() { 6, 8, 4, 11, 8, 6, 2, 10, 1, -1 },
		new() { 4, 1, 9, 4, 2, 1, 4, 6, 2, -1 },
		new() { 3, 8, 0, 4, 1, 9, 4, 2, 1, 4, 6, 2, -1 },
		new() { 6, 2, 4, 4, 2, 0, -1 },
		new() { 3, 8, 2, 8, 4, 2, 4, 6, 2, -1 },
		new() { 4, 6, 9, 6, 11, 3, 9, 6, 3, 9, 3, 1, -1 },
		new() { 8, 6, 11, 4, 6, 8, 9, 0, 1, -1 },
		new() { 11, 3, 6, 3, 0, 6, 0, 4, 6, -1 },
		new() { 8, 6, 11, 4, 6, 8, -1 },
		new() { 10, 7, 6, 10, 8, 7, 10, 9, 8, -1 },
		new() { 3, 7, 0, 7, 6, 10, 0, 7, 10, 0, 10, 9, -1 },
		new() { 6, 10, 7, 7, 10, 8, 8, 10, 1, 8, 1, 0, -1 },
		new() { 6, 10, 7, 10, 1, 7, 1, 3, 7, -1 },
		new() { 3, 2, 11, 10, 7, 6, 10, 8, 7, 10, 9, 8, -1 },
		new() { 2, 9, 0, 10, 9, 2, 6, 11, 7, -1 },
		new() { 0, 8, 3, 7, 6, 11, 1, 2, 10, -1 },
		new() { 7, 6, 11, 1, 2, 10, -1 },
		new() { 2, 1, 9, 2, 9, 7, 9, 8, 7, 6, 2, 7, -1 },
		new() { 2, 7, 6, 3, 7, 2, 0, 1, 9, -1 },
		new() { 8, 7, 0, 7, 6, 0, 6, 2, 0, -1 },
		new() { 7, 2, 3, 6, 2, 7, -1 },
		new() { 8, 1, 9, 3, 1, 8, 11, 7, 6, -1 },
		new() { 11, 7, 6, 1, 9, 0, -1 },
		new() { 6, 11, 7, 0, 8, 3, -1 },
		new() { 11, 7, 6, -1 },
		new() { 7, 11, 5, 5, 11, 10, -1 },
		new() { 10, 5, 11, 11, 5, 7, 0, 3, 8, -1 },
		new() { 7, 11, 5, 5, 11, 10, 0, 9, 1, -1 },
		new() { 7, 11, 10, 7, 10, 5, 3, 8, 1, 8, 9, 1, -1 },
		new() { 5, 2, 10, 5, 3, 2, 5, 7, 3, -1 },
		new() { 5, 7, 10, 7, 8, 0, 10, 7, 0, 10, 0, 2, -1 },
		new() { 0, 9, 1, 5, 2, 10, 5, 3, 2, 5, 7, 3, -1 },
		new() { 9, 7, 8, 5, 7, 9, 10, 1, 2, -1 },
		new() { 1, 11, 2, 1, 7, 11, 1, 5, 7, -1 },
		new() { 8, 0, 3, 1, 11, 2, 1, 7, 11, 1, 5, 7, -1 },
		new() { 7, 11, 2, 7, 2, 9, 2, 0, 9, 5, 7, 9, -1 },
		new() { 7, 9, 5, 8, 9, 7, 3, 11, 2, -1 },
		new() { 3, 1, 7, 7, 1, 5, -1 },
		new() { 8, 0, 7, 0, 1, 7, 1, 5, 7, -1 },
		new() { 0, 9, 3, 9, 5, 3, 5, 7, 3, -1 },
		new() { 9, 7, 8, 5, 7, 9, -1 },
		new() { 8, 5, 4, 8, 10, 5, 8, 11, 10, -1 },
		new() { 0, 3, 11, 0, 11, 5, 11, 10, 5, 4, 0, 5, -1 },
		new() { 1, 0, 9, 8, 5, 4, 8, 10, 5, 8, 11, 10, -1 },
		new() { 10, 3, 11, 1, 3, 10, 9, 5, 4, -1 },
		new() { 3, 2, 8, 8, 2, 4, 4, 2, 10, 4, 10, 5, -1 },
		new() { 10, 5, 2, 5, 4, 2, 4, 0, 2, -1 },
		new() { 5, 4, 9, 8, 3, 0, 10, 1, 2, -1 },
		new() { 2, 10, 1, 4, 9, 5, -1 },
		new() { 8, 11, 4, 11, 2, 1, 4, 11, 1, 4, 1, 5, -1 },
		new() { 0, 5, 4, 1, 5, 0, 2, 3, 11, -1 },
		new() { 0, 11, 2, 8, 11, 0, 4, 9, 5, -1 },
		new() { 5, 4, 9, 2, 3, 11, -1 },
		new() { 4, 8, 5, 8, 3, 5, 3, 1, 5, -1 },
		new() { 0, 5, 4, 1, 5, 0, -1 },
		new() { 5, 4, 9, 3, 0, 8, -1 },
		new() { 5, 4, 9, -1 },
		new() { 11, 4, 7, 11, 9, 4, 11, 10, 9, -1 },
		new() { 0, 3, 8, 11, 4, 7, 11, 9, 4, 11, 10, 9, -1 },
		new() { 11, 10, 7, 10, 1, 0, 7, 10, 0, 7, 0, 4, -1 },
		new() { 3, 10, 1, 11, 10, 3, 7, 8, 4, -1 },
		new() { 3, 2, 10, 3, 10, 4, 10, 9, 4, 7, 3, 4, -1 },
		new() { 9, 2, 10, 0, 2, 9, 8, 4, 7, -1 },
		new() { 3, 4, 7, 0, 4, 3, 1, 2, 10, -1 },
		new() { 7, 8, 4, 10, 1, 2, -1 },
		new() { 7, 11, 4, 4, 11, 9, 9, 11, 2, 9, 2, 1, -1 },
		new() { 1, 9, 0, 4, 7, 8, 2, 3, 11, -1 },
		new() { 7, 11, 4, 11, 2, 4, 2, 0, 4, -1 },
		new() { 4, 7, 8, 2, 3, 11, -1 },
		new() { 9, 4, 1, 4, 7, 1, 7, 3, 1, -1 },
		new() { 7, 8, 4, 1, 9, 0, -1 },
		new() { 3, 4, 7, 0, 4, 3, -1 },
		new() { 7, 8, 4, -1 },
		new() { 11, 10, 8, 8, 10, 9, -1 },
		new() { 0, 3, 9, 3, 11, 9, 11, 10, 9, -1 },
		new() { 1, 0, 10, 0, 8, 10, 8, 11, 10, -1 },
		new() { 10, 3, 11, 1, 3, 10, -1 },
		new() { 3, 2, 8, 2, 10, 8, 10, 9, 8, -1 },
		new() { 9, 2, 10, 0, 2, 9, -1 },
		new() { 8, 3, 0, 10, 1, 2, -1 },
		new() { 2, 10, 1, -1 },
		new() { 2, 1, 11, 1, 9, 11, 9, 8, 11, -1 },
		new() { 11, 2, 3, 9, 0, 1, -1 },
		new() { 11, 0, 8, 2, 0, 11, -1 },
		new() { 3, 11, 2, -1 },
		new() { 1, 8, 3, 9, 8, 1, -1 },
		new() { 1, 9, 0, -1 },
		new() { 8, 3, 0, -1 },
		new() { -1 },
	};
    
    
    public void StartMarchingCube() //called from chunk based rendering
    {
	    ResetSamplePoints();
	    if (CreateTemplateOnStart)
	    {
		    GenerateSamplePoints();
	    }
	    
	    UpdateMesh(); //needed to get triangles in MeshMaker
    }

    private void FixedUpdate()
    {
	    if (_updateClock > UpdateFrequency)
	    {
		    if (_samplesUpdated)
		    {
			    UpdateMesh();
			    _updateClock = 0;
		    }
	    }
	    else
	    {
		    _updateClock += Time.fixedDeltaTime;
	    }
    }

    public void SetSamplePointGrid(float[,,] samplePoints)
    {
	    _samplePoints = samplePoints;
	    
	    UpdateMesh();
    }

    public void SetSamplePoint(Vector3Int indexes, float value)
    {
	    SetSamplePoint(indexes.x, indexes.y, indexes.z, value);
    }

    public void SetSamplePoint(int x, int y, int z, float value)
    {
	    _samplePoints[x, y, z] = value;
    }
	
    /// <summary>
    /// Adds to the sample points surrounding this object
    /// </summary>
    /// <param name="position">Position in between the sample points</param>
    /// <param name="value">Total value that will be added onto the sample points</param>
    public void AddToSamplePoints(Vector3 position, float value)
    {
	    if (TryGetComponent(out TerrainGenerator terrain))
	    {
		    position -= terrain.chunkOffset;
	    }
	    
	    Vector3Int[] points =
	    {
		    GetRoundedSamplePoint(position, new Vector3Int(0, 0, 0)),
		    GetRoundedSamplePoint(position, new Vector3Int(1, 0, 0)),
		    GetRoundedSamplePoint(position, new Vector3Int(0, 1, 0)),
		    GetRoundedSamplePoint(position, new Vector3Int(1, 1, 0)),
		    GetRoundedSamplePoint(position, new Vector3Int(0, 0, 1)),
		    GetRoundedSamplePoint(position, new Vector3Int(1, 0, 1)),
		    GetRoundedSamplePoint(position, new Vector3Int(0, 1, 1)),
		    GetRoundedSamplePoint(position, new Vector3Int(1, 1, 1)),
	    };
	    
	    foreach (Vector3Int point in points)
	    {
		    if (point.x < 0f || point.y < 0f || point.z < 0f)
		    {
			    continue;
		    }
		    if (point.x > GridSize.x || point.y > GridSize.y || point.z > GridSize.z)
		    {
			    continue;
		    }
		    float distance = (position - (Vector3)point).magnitude;
		    float influence = Mathf.InverseLerp(MAX_CUBE_DIST, 0, distance);
			
		    float newSample = _samplePoints[point.x, point.y, point.z] + value * influence; 
		    _samplePoints[point.x, point.y, point.z] = Mathf.Clamp(newSample, 0f, 1f);
	    }

	    _samplesUpdated = true;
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

    [Button]
    private void GenerateSamplePoints()
    {
	    ResetSamplePoints();
	    
	    GetComponent<TerrainGenerator>().GenerateAndLoadTerrain();
	    
	    // for (int x = 0; x < _samplePoints.GetLength(0); x++)
	    // {
		   //  for (int y = 0; y < _samplePoints.GetLength(1); y++)
		   //  {
			  //   for (int z = 0; z < _samplePoints.GetLength(2); z++)
			  //   {
				 //    _samplePoints[x, y, z] = Get3DNoise(x, y, z);
			  //   }
		   //  }
	    // }
    }
	
    public void ResetSamplePoints()
    {
        _samplePoints = new float[GridSize.x + 1, GridSize.y + 1, GridSize.z + 1];
    }
    
    private float Get3DNoise(int x, int y, int z)
    {
	    float a = (float)x / _samplePoints.GetLength(0);
	    float b = (float)y / _samplePoints.GetLength(1);
	    float c = (float)z / _samplePoints.GetLength(2);
        
	    float value = Mathf.PerlinNoise(a, b) + Mathf.PerlinNoise(a, c) + Mathf.PerlinNoise(b, c);
	    return value / 3;
    }
	
    [Button]
    private void UpdateMesh()
    {
	    float startTime = Time.realtimeSinceStartup;

	    _samplesUpdated = false;
	    if (_samplePoints == null)
	    {
		    ResetSamplePoints();
	    }

	    MeshMaker.InstantiateMesh();
	    
	    for (int x = 0; x < _samplePoints.GetLength(0); x++)
	    {
		    for (int y = 0; y < _samplePoints.GetLength(1); y++)
		    {
			    for (int z = 0; z < _samplePoints.GetLength(2); z++)
			    {
				    float v = _samplePoints[x, y, z];
			    }
		    }
	    }

	    for (int x = 0; x < GridSize.x; x++)
	    {
		    for (int y = 0; y < GridSize.y; y++)
		    {
			    for (int z = 0; z < GridSize.z; z++)
			    {
				    MarchCube(x, y, z);
			    }
		    }
	    }

	    MeshMaker.FinalizeMesh();
	    
	    Debug.Log($"Time to UpdateMesh: {Time.realtimeSinceStartup - startTime}");
    }

    private void MarchCube(int x, int y, int z)
    {
	    GetCubeValues(x, y, z, out float[] values, out Vector3[] positions);
	    int triangulationIndex = 0;
	    
	    for (int v = 0; v < values.Length; v++)
	    {
		    if (values[v] >= VisibilityThreshold)
		    {
			    triangulationIndex += (int)Mathf.Pow(2, v);
		    }
	    }
	    
	    List<int> triangulation = TriangleTable[triangulationIndex];
	    for (int i = 0; i < triangulation.Count; i += 3)
	    {
		    if (triangulation[i] < 0) break;
			
		    Gizmos.color = new Color(0, 1, 0, 0.25f);
		    Vector3 pointA = GetPointFromEdge(values, positions, triangulation[i]);
		    Vector3 pointB = GetPointFromEdge(values, positions, triangulation[i + 1]);
		    Vector3 pointC = GetPointFromEdge(values, positions, triangulation[i + 2]);
			
		    Gizmos.color = Color.green;
		    MeshMaker.AddTriangle(pointA, pointB, pointC);
	    }
    }

    private void MarchCubeGizmos(int x, int y, int z)
    {
        GetCubeValues(x, y, z, out float[] values, out Vector3[] positions);
        int triangulationIndex = 0;
	    
        for (int v = 0; v < values.Length; v++)
        {
            if (values[v] >= VisibilityThreshold)
            {
                triangulationIndex += (int)Mathf.Pow(2, v);

                if (showVisibleSamples)
                {
	                float t = Mathf.InverseLerp(VisibilityThreshold, 1.0f, values[v]);
	                Gizmos.color = Color.Lerp(Color.black, Color.white, t);
	                Gizmos.DrawSphere(positions[v], 0.1f);
                }
            }
            else if (showHiddenSamples)
            {
                Gizmos.color = Color.black;
                Gizmos.DrawWireSphere(positions[v], 0.1f);
            }
        }
		
        List<int> triangulation = TriangleTable[triangulationIndex];
        for (int i = 0; i < triangulation.Count; i += 3)
        {
            if (triangulation[i] < 0) break;
			
            Gizmos.color = new Color(0, 1, 0, 0.25f);
            Vector3 pointA = GetPointFromEdge(values, positions, triangulation[i]);
            Vector3 pointB = GetPointFromEdge(values, positions, triangulation[i + 1]);
            Vector3 pointC = GetPointFromEdge(values, positions, triangulation[i + 2]);
			
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(pointA, 0.025f);
            Gizmos.DrawWireSphere(pointB, 0.025f);
            Gizmos.DrawWireSphere(pointC, 0.025f);

            Gizmos.DrawLine(pointA, pointB);
            Gizmos.DrawLine(pointB, pointC);
            Gizmos.DrawLine(pointC, pointA);
        }
    }

    private void GetCubeValues(int x, int y, int z, out float[] values, out Vector3[] positions)
    {
        values = new float[8];
        positions = new Vector3[8];
        for (int i = 0; i < values.Length; i++)
        {
            positions[i] = new Vector3(x + VertexPositions[i].x, y + VertexPositions[i].y, z + VertexPositions[i].z);
            values[i] = _samplePoints[(int)positions[i].x, (int)positions[i].y, (int)positions[i].z];
        }
    }

    private Vector3 GetPointFromEdge(float[] vertexValues, Vector3[] vertexPositions, int edgeIndex)
    {
        int p0 = Edges[edgeIndex].x;
        int p1 = Edges[edgeIndex].y;

        if (showGridLines)
        {
	        Gizmos.DrawLine(vertexPositions[p0], vertexPositions[p1]);
        }
	    
        Vector3 pointA = vertexPositions[p0];
        Vector3 pointB = vertexPositions[p1];
        
        // TODO: Figure out how to get values back
        float valueA = vertexValues[p0];
        float valueB = vertexValues[p1];

        float t = (valueA + valueB) / 2;
        if (valueA < valueB)
        {
            t = 1.0f - t;
        }
	    
        return Vector3.Lerp(pointA, pointB, t);
    }

    void OnDrawGizmos()
    {
	    if (!showGizmos)
	    {
		    return;
	    }
	    
        if (_samplePoints == null)
        {
	        ResetSamplePoints();
        }
        
        Gizmos.color = Color.white;
        for (int x = 0; x < _samplePoints.GetLength(0); x++)
        {
            for (int y = 0; y < _samplePoints.GetLength(1); y++)
            {
                for (int z = 0; z < _samplePoints.GetLength(2); z++)
                {
                    float v = _samplePoints[x, y, z];
                }
            }
        }

        for (int x = 0; x < GridSize.x; x++)
        {
	        for (int y = 0; y < GridSize.y; y++)
	        {
		        for (int z = 0; z < GridSize.z; z++)
		        {
			        MarchCubeGizmos(x, y, z);
		        }
	        }
        }
    }
}
