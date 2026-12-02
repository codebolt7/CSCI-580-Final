using System.Collections.Generic;
using HydraulicErosion;
using UnityEngine;
using UnityEngine.Serialization;

public class CloudGenerator : Perlin3D
{
    [Header("Cloud-Specific Noise Parameters")]
    [SerializeField] private float noiseScale = 10;
    [SerializeField, Range(0,1)] private float noiseSampleFrequency = 0.5f;
    
    [Header("Clouds")]
    [SerializeField] private Material cloudMat;
    [SerializeField, Range(0,1)] private float cloudThreshold = 0.5f;
    [SerializeField, Range(0, 1)] private float rainThreshold = 0.6f;
    [SerializeField] private int cloudSizeRain = 10;    // min cloud size (cell count) to place a rain spawner
    private Texture3D _densityTexture;
    
    [Header("Wind")] 
    [SerializeField] private Vector3 windDir = Vector3.zero;
    [SerializeField] private float windSpeed = 1.0f;
    private Vector3 _windOffset = Vector3.zero;
    private Vector3 _currWindSpeed =  Vector3.zero;

    [Header("Rain")] 
    [SerializeField] private GameObject rainSpawnerPrefab;
    private RainSpawning _rainSpawnScript;
    private List<GameObject> _spawners = new();

    [Header("Shadows")] 
    [SerializeField] private Material meshMat;
    private Texture2D _cloudShadowTexture;

    private void Start()
    {
        _rainSpawnScript =  rainSpawnerPrefab.GetComponent<RainSpawning>();
        
        UIManager.Instance.OnRegenerate += UpdateInputValues;

        _currWindSpeed = windDir * windSpeed;
        InitializeInputValues();
        CreateClouds();
    }

    private void Update()
    {
        UpdateWindOffset();
    }

    private void UpdateInputValues()
    {
        if (!_generationComplete) return;

        noiseScale = UIManager.Instance.GetCloudScale();
        _currWindSpeed = windDir * UIManager.Instance.GetWindSpeed();
        cloudThreshold = UIManager.Instance.GetCloudThreshold();
        rainThreshold = UIManager.Instance.GetRainThreshold();
        _rainSpawnScript.maxParticleDistanceFromSpawner = UIManager.Instance.GetRainSpread();
        _rainSpawnScript.rainParticlesPerUpdate = UIManager.Instance.GetRainPower();
        _rainSpawnScript.maxRainParticles = (int)_rainSpawnScript.rainParticlesPerUpdate * 1000;
        
        CreateClouds();
    }

    private void InitializeInputValues()
    {
        UIManager.Instance.SetCloudScale(noiseScale);
        UIManager.Instance.SetWindSpeed(windSpeed);
        UIManager.Instance.SetCloudThreshold(cloudThreshold);
        UIManager.Instance.SetRainThreshold(rainThreshold);
        UIManager.Instance.SetRainPower(_rainSpawnScript.rainParticlesPerUpdate);
        UIManager.Instance.SetRainSpread(_rainSpawnScript.maxParticleDistanceFromSpawner);
    }

    private void UpdateWindOffset()
    {
        if (!_generationComplete) return;
        
        Vector3 windMovement = _currWindSpeed * Time.deltaTime;
        _windOffset += windMovement;

        cloudMat.SetVector("_WindOffset", _windOffset);
        meshMat.SetVector("_CloudShadowOffset", _windOffset);

        foreach (var spawner in _spawners)
        {
            Vector3 localPos = transform.InverseTransformPoint(spawner.transform.position);
            localPos -= windMovement;

            localPos.x = Mathf.Repeat(localPos.x + 0.5f, 1f) - 0.5f;
            localPos.y = Mathf.Repeat(localPos.y + 0.5f, 1f) - 0.5f;
            localPos.z = Mathf.Repeat(localPos.z + 0.5f, 1f) - 0.5f;

            spawner.transform.position = transform.TransformPoint(localPos);
        }
    }

    private void CreateClouds()
    {
        _generationComplete = false;
        
        noiseArrSizeX = (int)(transform.localScale.x * noiseScale);
        noiseArrSizeY = (int)(transform.localScale.y * noiseScale);
        noiseArrSizeZ = (int)(transform.localScale.z * noiseScale);

        _windOffset = Vector3.zero;
        CreatePerlinTexture();
        cloudMat.SetTexture("_DensityTexture", _densityTexture);
        cloudMat.SetFloat("_CloudThreshold", cloudThreshold);
        
        meshMat.SetTexture("_CloudShadowTexture", _cloudShadowTexture);
        meshMat.SetFloat("_CloudShadowThreshold", cloudThreshold);
        meshMat.SetMatrix("_CloudWorldToLocal", transform.worldToLocalMatrix);
        PlaceSpawners();
    }

    private void PlaceSpawners()
    {
        DestroySpawners();
        HashSet<Vector3> parsedCells = new HashSet<Vector3>();
        
        for (int z = 0; z < noiseArrSizeZ; z++)
        {
            for (int y = 0; y < noiseArrSizeY; y++)
            {
                for (int x = 0; x < noiseArrSizeX; x++)
                {
                    Vector3 pos = new Vector3(x, y, z);
                    
                    if (!InArrRange(x, y, z) || parsedCells.Contains(pos)) continue;
                    
                    int cloudSize = 0;
                    Vector3 cumulativePos = Vector3.zero;
                    
                    Stack<Vector3> cloudStack = new Stack<Vector3>();
                    cloudStack.Push(pos);
                    
                    while (cloudStack.Count > 0)
                    {
                        Vector3 top = cloudStack.Pop();
                        if (!InArrRange((int)top.x, (int)top.y, (int)top.z) || !parsedCells.Add(top)) continue;
                        
                        float noiseVal = GetPerlinAtPos((int)top.x, (int)top.y, (int)top.z);
                        if (noiseVal < rainThreshold)
                        {
                            continue;
                        }
                        
                        cloudSize++;
                        cumulativePos += top;
                        
                        // add adjacent cells (no diagonals because i said so)
                        cloudStack.Push(top + Vector3.up);
                        cloudStack.Push(top + Vector3.down);
                        
                        cloudStack.Push(top + Vector3.left);
                        cloudStack.Push(top + Vector3.right);
                        
                        cloudStack.Push(top + Vector3.forward);
                        cloudStack.Push(top + Vector3.back);
                    }

                    if (cloudSize == 0 || cloudSize < cloudSizeRain) continue;
                    
                    cumulativePos /= cloudSize;
                    Vector3 posNorm = new(
                        cumulativePos.x / (noiseArrSizeX - 1),
                        cumulativePos.y / (noiseArrSizeY - 1),
                        cumulativePos.z / (noiseArrSizeZ - 1)
                    );                    
                    Vector3 localPos = posNorm - Vector3.one * 0.5f;
                    Vector3 worldPos = transform.TransformPoint(localPos);

                    _spawners.Add(Instantiate(rainSpawnerPrefab, worldPos, Quaternion.identity));
                }
            }
        }
        Debug.Log("generation complete");
        _generationComplete = true;
    }
    
    /* GOAL: find center of cloud
     * if (density value above threshold and cell not in parsed cloud cells):
     * - add cell to cloud stack
     * - while (cloud stack is not empty):
     * - - pop stack
     * - - increment cell count by 1
     * - - increment pos variable by cell's position
     * - - add adjacent clouds to cloud stack (check array bounds and parsed cell set)
     * - end while ~~
     * - divide cumulative_pos by cell count (floor)
     * - place spawner at averaged_pos
     */

    private void DestroySpawners()
    {
        foreach (var spawner in _spawners)
        {
            Destroy(spawner);
        }
        _spawners.Clear();
    }
   
    private void CreatePerlinTexture()
    {
        Texture3D noiseTexture = new(noiseArrSizeX, noiseArrSizeY, noiseArrSizeZ, TextureFormat.RFloat, false);
        Texture2D cloudShadowTexture = new(noiseArrSizeX, noiseArrSizeZ, TextureFormat.RFloat, false);
        
        float[] noiseValues = new float[noiseArrSizeX * noiseArrSizeY * noiseArrSizeZ];
        float[] shadowValues = new float[noiseArrSizeX * noiseArrSizeZ];
        
        GenerateGradientGrid();
        NoiseArray = new float[noiseArrSizeX, noiseArrSizeY, noiseArrSizeZ];
        
        for (int z = 0; z < noiseArrSizeZ; z++)
        {
            for (int x = 0; x < noiseArrSizeX; x++)
            {
                float cumulativeNoise = 0;
                for (int y = 0; y < noiseArrSizeY; y++)
                {
                    float noise = CalcPerlinAtPos(x * noiseSampleFrequency, y * noiseSampleFrequency, z * noiseSampleFrequency);
                    cumulativeNoise += noise;
                    int index = x + y * noiseArrSizeX + z * noiseArrSizeX * noiseArrSizeY;

                    noiseValues[index] = noise;
                    NoiseArray[x, y, z] = noise;
                }
                shadowValues[x + z * noiseArrSizeX] = Mathf.Clamp01(cumulativeNoise/ noiseArrSizeY);
            }
        }
        noiseTexture.wrapMode = TextureWrapMode.Repeat;
        noiseTexture.filterMode = FilterMode.Bilinear;
        noiseTexture.SetPixelData(noiseValues, 0);
        noiseTexture.Apply();

        cloudShadowTexture.wrapMode = TextureWrapMode.Repeat;
        cloudShadowTexture.filterMode = FilterMode.Bilinear;
        cloudShadowTexture.SetPixelData(shadowValues, 0);
        cloudShadowTexture.Apply();
        
        _densityTexture = noiseTexture;
        _cloudShadowTexture = cloudShadowTexture;
    }

    private bool InArrRange(int x, int y, int z)
    {
        return x >= 0 && x < noiseArrSizeX && 
               y >= 0 && y < noiseArrSizeY && 
               z >= 0 && z < noiseArrSizeZ;
    }
    
    protected override void OnValidate()
    {
        if (regenerate)
        {
            regenerate = false;
            CreateClouds();
        }
    }
}
