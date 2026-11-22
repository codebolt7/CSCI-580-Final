using System;
using UnityEngine;

public class CloudGenerator : Perlin3D
{
    [Header("Material Parameters")]
    [SerializeField] private Material cloudMat;
    private Texture3D _densityTexture;

    private void Start()
    {
        CreateClouds();
    }

    private void CreateClouds()
    {
        _densityTexture = CreatePerlinTexture();
        cloudMat.SetTexture("_DensityTexture", _densityTexture);
    }
    
    private Texture3D CreatePerlinTexture()
    {
        int textureSize = noiseArrSizeX;
        Texture3D noiseTexture = new(textureSize, textureSize, textureSize, TextureFormat.RFloat, false);
        float[] noiseValues = new float[textureSize * textureSize * textureSize];
        
        GenerateGradientGrid();

        for (int z = 0; z < textureSize; z++)
        {
            for (int y = 0; y < textureSize; y++)
            {
                for (int x = 0; x < textureSize; x++)
                {
                    float scale = (float)gradientGridSize / textureSize;
                    float noise = (GetPerlinAtPos(x * scale, y * scale, z * scale) + 1) / 2;
                    int index = x + y * textureSize + z * textureSize * textureSize;
                    noiseValues[index] = noise;
                }
            }
        }
        noiseTexture.wrapMode = TextureWrapMode.Repeat;
        noiseTexture.filterMode = FilterMode.Bilinear;
        noiseTexture.SetPixelData(noiseValues, 0);
        noiseTexture.Apply();
        
        return noiseTexture;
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
