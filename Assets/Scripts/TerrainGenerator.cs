using NaughtyAttributes;
using UnityEngine;

public class TerrainGenerator : MonoBehaviour
{
  [SerializeField] int xSize = 10;
    [SerializeField] int zSize = 10;
    
    public int gridSize = 48;

    [SerializeField] int xOffset;
    [SerializeField] int zOffset;

    [SerializeField] float noiseScale = 0.03f;
    [SerializeField] float heightMultiplier = 7;

    [SerializeField] Gradient terrainGradient;
    [SerializeField] Material mat;

    private Mesh mesh;
    private Texture2D gradientTexture;

    void Start()
    {
        mesh = new Mesh();
        GetComponent<MeshFilter>().mesh = mesh;

        //GenerateTerrain();
        GradientToTexture();
    }

    void Update()
    {
        //GenerateTerrain();
        GradientToTexture();

        float minTerrainHeight = mesh.bounds.min.y + transform.position.y - 0.1f;
        float maxTerrainHeight = mesh.bounds.max.y + transform.position.y + 0.1f;

        mat.SetTexture("terrainGradient", gradientTexture);

        mat.SetFloat("minTerrainHeight", minTerrainHeight);
        mat.SetFloat("maxTerrainHeight", maxTerrainHeight);
    }

    private void GradientToTexture()
    {
        gradientTexture = new Texture2D(1, 100);
        Color[] pixelColors = new Color[100];

        for(int i = 0; i < 100; i++)
        {
            pixelColors[i] = terrainGradient.Evaluate((float)i / 100);
        }

        gradientTexture.SetPixels(pixelColors);
        gradientTexture.Apply();
    }

    private void GenerateTerrain()
    {
        //VERTICES
        Vector3[] vertices = new Vector3[(xSize + 1) * (zSize + 1)];

        int i = 0;
        for(int z = 0; z <= zSize; z++)
        {
            for(int x = 0; x <= xSize; x++)
            {
                float yPos = Mathf.PerlinNoise((x + xOffset) * noiseScale, (z + zOffset) * noiseScale) * heightMultiplier;
                vertices[i] = new Vector3(x, yPos, z);
                i++;
            }
        }

        //TRIANGLES
        int[] triangles = new int[xSize * zSize * 6];

        int vertex = 0;
        int triangleIndex = 0;

        for(int z = 0; z < zSize; z++)
        {
            for(int x = 0; x < xSize; x++)
            {
                triangles[triangleIndex + 0] = vertex + 0;
                triangles[triangleIndex + 1] = vertex + xSize + 1;
                triangles[triangleIndex + 2] = vertex + 1;

                triangles[triangleIndex + 3] = vertex + 1;
                triangles[triangleIndex + 4] = vertex + xSize + 1;
                triangles[triangleIndex + 5] = vertex + xSize + 2;

                vertex++;
                triangleIndex += 6;
            }
            vertex++;
        }

        mesh.Clear();

        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
    }

    [Button]
    private void GenerateAndLoadTerrain()
    {
        MarchingCubes marchingCubes = FindAnyObjectByType<MarchingCubes>(); //assumes 1 marchingCubes per scene

        float[,,] terrainGrid = new float[gridSize+1,gridSize+1,gridSize+1];
        
        marchingCubes.GridSize = new Vector3Int(gridSize, gridSize, gridSize);

        int i = 0;
        for(int z = 0; z <= gridSize; z++)
        {
            for(int x = 0; x <= gridSize; x++)
            {
                float yPos = Mathf.PerlinNoise((x + xOffset) * noiseScale, (z + zOffset) * noiseScale) * heightMultiplier;

                for (int y = 0; y <= gridSize; y++)
                {
                    terrainGrid[x, y, z] = yPos - y;
                }
            }
        }
        
        Debug.Log("setting terrain grid: " + terrainGrid);
        
        marchingCubes.SetSamplePointGrid(terrainGrid);
        
        // GenerateTerrain();
        //
        // Debug.Log("Vertices: " + mesh.vertices);
    }

}
