using System;
using UnityEngine;

public class NoiseDensityGen : MonoBehaviour
{
    [Header("Noise Parameters")]
    [SerializeField] private int gradientGridSize = 5;
    private Vector3[,,] _gradientGrid;
    
    [Header("Material Parameters")]
    [SerializeField] private Material cloudMat;
    [SerializeField] private int textureSize = 100;
    private Texture3D _densityTexture;

    [Header("Generation Testing")]
    [SerializeField] private bool regenerate = false;
    [SerializeField] private bool useSeed = true;
    [SerializeField] private int seed = 35;

    private void Start()
    {
        CreateClouds();
    }

    private void CreateClouds()
    {
        GenerateDensityGrid();
        _densityTexture = CreatePerlinTex();
        cloudMat.SetTexture("_DensityTexture", _densityTexture);
    }

    private void GenerateDensityGrid()
    {
        if (useSeed) UnityEngine.Random.InitState(seed);
        
        _gradientGrid = new Vector3[gradientGridSize, gradientGridSize, gradientGridSize];
        
        for (int i = 0; i < gradientGridSize; i++) {
            for (int j = 0; j < gradientGridSize; j++) {
                for (int k = 0; k < gradientGridSize; k++)
                {
                    float u1 = UnityEngine.Random.Range(0f, 1f);
                    float u2 = UnityEngine.Random.Range(0f, 1f);

                    float phi = 2 * Mathf.PI * u1;
                    float theta = Mathf.Acos(1 - 2 * u2);

                    float x = Mathf.Sin(theta) * Mathf.Cos(phi);
                    float y = Mathf.Sin(theta) * Mathf.Sin(phi);
                    float z = Mathf.Cos(theta);

                    _gradientGrid[i, j, k] = new(x, y, z);
                }
            }
        }
    }
    
    private Vector3 GetGradient(int x, int y, int z)
    {
        x = (x % gradientGridSize + gradientGridSize) % gradientGridSize;
        y = (y % gradientGridSize + gradientGridSize) % gradientGridSize;
        z = (z % gradientGridSize + gradientGridSize) % gradientGridSize;
        return _gradientGrid[x, y, z];
    }
    
    private float Lerp(float a, float b, float t) {
        return b * t + a * (1 - t);
    }
    
    private float Bilerp(float a, float b, float c, float d, float t0, float t1)
    {
        return Lerp(
            Lerp(a, b, t0),
            Lerp(c, d, t0),
            t1
        );
    }

    private float Trilerp(
        float a, float b, float c, float d,
        float e, float f, float g, float h,
        float t0, float t1, float t2)
    {
        float lower = Bilerp(a, b, c, d, t0, t1);
        float upper = Bilerp(e, f, g, h, t0, t1);

        return Lerp(lower, upper, t2);
    }

    private float Fade(float x) {
        return x * x * x * (x * (x * 6.0f - 15.0f) + 10.0f);
    }

    private float GetPerlin(float x, float y, float z)
    {
        int x0 = Mathf.FloorToInt(x);
        int y0 = Mathf.FloorToInt(y);
        int z0 = Mathf.FloorToInt(z);

        int x1 = x0 + 1;
        int y1 = y0 + 1;
        int z1 = z0 + 1;

        float dx = x - x0;
        float dy = y - y0;
        float dz = z - z0;

        Vector3 p = new(dx, dy, dz);

        float a = Vector3.Dot(GetGradient(x0, y0, z0), p);
        float b = Vector3.Dot(GetGradient(x1, y0, z0), p - Vector3.right);
        float c = Vector3.Dot(GetGradient(x0, y1, z0), p - Vector3.up);
        float d = Vector3.Dot(GetGradient(x1, y1, z0), p - Vector3.right - Vector3.up);

        float e = Vector3.Dot(GetGradient(x0, y0, z1), p - Vector3.forward);
        float f = Vector3.Dot(GetGradient(x1, y0, z1), p - Vector3.right - Vector3.forward);
        float g = Vector3.Dot(GetGradient(x0, y1, z1), p - Vector3.up - Vector3.forward);
        float h = Vector3.Dot(GetGradient(x1, y1, z1), p - Vector3.one);
        
        return Trilerp(a, b, c, d, e, f, g, h, Fade(dx), Fade(dy), Fade(dz));
    }

    private Texture3D CreatePerlinTex()
    {
        Texture3D densityTexture = new(textureSize, textureSize, textureSize, TextureFormat.RFloat, false);
        
        float[] densityValues = new float[textureSize * textureSize * textureSize];

        for (int z = 0; z < textureSize; z++)
        {
            for (int y = 0; y < textureSize; y++)
            {
                for (int x = 0; x < textureSize; x++)
                {
                    float scale = (float)gradientGridSize / textureSize;
                    float noise = (GetPerlin(x * scale, y * scale, z * scale) + 1) / 2;
                    int index = x + y * textureSize + z * textureSize * textureSize;
                    densityValues[index] = noise;
                }
            }
        }
        densityTexture.wrapMode = TextureWrapMode.Repeat;
        densityTexture.filterMode = FilterMode.Bilinear;
        densityTexture.SetPixelData(densityValues, 0);
        densityTexture.Apply();
        
        return densityTexture;
    }

    private void OnValidate()
    {
        if (regenerate)
        {
            regenerate = false;
            CreateClouds();
        }
    }
}
