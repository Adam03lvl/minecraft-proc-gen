using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

public enum BlockType
{
  Empty,
  Bedrock,
  Stone,
  Grass,
  Dirt,
  Snow,
  Obsidian,
  Portal,
  Water
}

public class Chunk : MonoBehaviour
{
  public static readonly int CHUNK_WIDTH = 32;
  public static readonly int CHUNK_HEIGHT = 128;
  public static readonly int CHUNK_DEPTH = 32;
  public static readonly float SEA_LEVEL = 40.7f;
  public static readonly float SNOW_LEVEL = 100f;
  public static readonly float MOUNTAIN_LEVEL = 110f;

  public Material bedrockMaterial;
  public Material stoneMaterial;
  public Material grassMaterial;
  public Material dirtMaterial;
  public Material snowMaterial;
  public Material waterMaterial;
  public Material obsidianMaterial;
  public Material portalMaterial;

  private int2 chunkCoordinates;
  private BlockType[] blocks;

  private Dictionary<BlockType, MeshData> meshDataByType = new Dictionary<BlockType, MeshData>();
  private Dictionary<BlockType, GameObject> blockObjects = new Dictionary<BlockType, GameObject>();

  private class MeshData
  {
    // allocated sizes are from maximum possible amounts
    public List<Vector3> Vertices = new List<Vector3>(16384);
    public List<int> Triangles = new List<int>(24576);
    public List<Vector2> UVs = new List<Vector2>(16384);
    public Mesh Mesh;
    public MeshRenderer Renderer;
  }

  private void Awake()
  {
    if (bedrockMaterial == null) Debug.LogWarning("Bedrock material not assigned");
    if (stoneMaterial == null) Debug.LogWarning("Stone material not assigned");
    if (grassMaterial == null) Debug.LogWarning("Grass material not assigned");
    if (dirtMaterial == null) Debug.LogWarning("Dirt material not assigned");
    if (snowMaterial == null) Debug.LogWarning("Snow material not assigned");
    if (obsidianMaterial == null) Debug.LogWarning("Obsidian material not assigned");
    if (waterMaterial == null) Debug.LogWarning("Portal material not assigned");
    if (waterMaterial == null) Debug.LogWarning("Water material not assigned");

    blocks = new BlockType[CHUNK_WIDTH * CHUNK_HEIGHT * CHUNK_DEPTH];

    InitializeMeshData(BlockType.Bedrock, "Bedrock");
    InitializeMeshData(BlockType.Stone, "Stone");
    InitializeMeshData(BlockType.Grass, "Grass");
    InitializeMeshData(BlockType.Dirt, "Dirt");
    InitializeMeshData(BlockType.Snow, "Snow");
    InitializeMeshData(BlockType.Obsidian, "Obsidian");
    InitializeMeshData(BlockType.Portal, "Portal");
    InitializeMeshData(BlockType.Water, "Water");
  }

  private void InitializeMeshData(BlockType blockType, string name)
  {
    GameObject blockObject = new GameObject(name);
    blockObject.transform.parent = transform;

    MeshData meshData = new MeshData
    {
      Mesh = blockObject.AddComponent<MeshFilter>().mesh,
      Renderer = blockObject.AddComponent<MeshRenderer>()
    };

    meshDataByType[blockType] = meshData;
    blockObjects[blockType] = blockObject;
  }

  public void GenerateChunk(int2 coordinates, bool shouldRenderPortal)
  {
    chunkCoordinates = coordinates;

    transform.position = new Vector3(
        chunkCoordinates.x * CHUNK_WIDTH,
        0,
        chunkCoordinates.y * CHUNK_DEPTH
    );

    GenerateTerrainData();
    GenerateTesselatedPlane(CHUNK_WIDTH, CHUNK_DEPTH);
    if (shouldRenderPortal) GeneratePortal();
    BuildMeshes();

    ApplyMaterials();
  }

  private void GenerateTerrainData()
  {
    // compute all noise values once
    float[,] continentalnessNoise = GenerateNoiseMap(0.005f, 0, 0);
    float[,] erosionNoise = GenerateNoiseMap(0.005f, 500f, 500f);
    float[,] rockyNoise = GenerateNoiseMap(0.005f, 250f, 250f);
    float[,] moistureNoise = GenerateNoiseMap(0.005f, 250f, 250f);
    float[,] tempNoise = GenerateNoiseMap(0.005f, 500f, 500f);
    float[,] mediumDetailsNoise = GenerateNoiseMap(0.03f, 0, 0);
    float[,] smallDetailsNoise = GenerateNoiseMap(0.1f, 0, 0);

    // Calculate terrain height for each column once
    float[,] terrainHeight = new float[CHUNK_WIDTH, CHUNK_DEPTH];

    for (int x = 0; x < CHUNK_WIDTH; x++)
    {
      for (int z = 0; z < CHUNK_DEPTH; z++)
      {
        // Calculate terrain height based on noise values
        float continental = continentalnessNoise[x, z];
        float continentalHeight;

        // Splines for Continentalness
        if (continental < 0.2f)
          continentalHeight = 20f + continental * 100f; // (20 - 40)
        else if (continental < 0.5f)
          continentalHeight = 40f + (continental - 0.2f) * 70f; // (40-60)
        else if (continental < 0.6f)
          continentalHeight = 60f; // (60)
        else if (continental < 0.7f)
          continentalHeight = 60f + (continental - 0.6f) * 400f; // (60-100)
        else if (continental < 0.8f)
          continentalHeight = 100f; // high flat planes(100)
        else
          continentalHeight = 100f + (continental - 0.8f) * 100f; // (100 - 128)

        // Erosion reduces terrain height
        float erosionFactor = Mathf.Lerp(1f, 0.4f, erosionNoise[x, z]);

        // Add detail noise layers
        float mediumDetails = mediumDetailsNoise[x, z] * 15f;
        float smallDetails = smallDetailsNoise[x, z] * 5f;

        // wrap it all up
        terrainHeight[x, z] = continentalHeight * erosionFactor + mediumDetails + smallDetails * 0.5f;
      }
    }

    // Fill the blocks
    for (int x = 0; x < CHUNK_WIDTH; x++)
    {
      for (int z = 0; z < CHUNK_DEPTH; z++)
      {
        float height = terrainHeight[x, z];

        for (int y = 0; y < CHUNK_HEIGHT; y++)
        {
          int index = GetBlockIndex(x, y, z);
          int blockBeneath = GetBlockIndex(x, y-1, z);

          // Bedrock
          if (y < UnityEngine.Random.Range(1, 10))
          {
            blocks[index] = BlockType.Bedrock;
            continue;
          }

          // air
          if (y > height)
          {
            blocks[index] = BlockType.Empty;
            continue;
          }

          // aesop rock (underground)
          if (y <= height - 4)
          {
            blocks[index] = BlockType.Stone;
            continue;
          }

          // Mountains: 120+
          if (y > MOUNTAIN_LEVEL)
          {
            if (rockyNoise[x, z] >= 0.6f)
              blocks[index] = BlockType.Stone;
            else if (tempNoise[x, z] <= 0.2f)
              blocks[index] = BlockType.Snow;
            else if (moistureNoise[x, z] >= 0.8f)
              blocks[index] = BlockType.Dirt;
            else
              blocks[index] = BlockType.Grass;
            continue;
          }

          // Snow Heights: 100 - 120
          if (y > SNOW_LEVEL)
          {
            if (tempNoise[x, z] <= 0.3f)
              blocks[index] = BlockType.Snow;
            else if (rockyNoise[x, z] >= 0.8f)
              blocks[index] = BlockType.Stone;
            else if (moistureNoise[x, z] >= 0.8f)
              blocks[index] = BlockType.Dirt;
            else
              blocks[index] = BlockType.Grass;
            continue;
          }

          // Under Water: 40-
          if (y < SEA_LEVEL - UnityEngine.Random.Range(0, 1))
          {
            if (rockyNoise[x, z] >= 0.6f)
              blocks[index] = BlockType.Stone;
            else
              blocks[index] = BlockType.Dirt;
            continue;
          }

          // Rest of surface: 50 - 100
          if (rockyNoise[x, z] >= UnityEngine.Random.Range(.7f, 1f) )
            blocks[index] = BlockType.Stone;
          else if (moistureNoise[x, z] >= UnityEngine.Random.Range(.7f, 1f))
            blocks[index] = BlockType.Dirt;
          else
            blocks[index] = BlockType.Grass;
        }
      }
    }
  }

  private void GenerateTesselatedPlane(int xSquares, int zSquares)
  {
    MeshData waterData = meshDataByType[BlockType.Water];
    // Create vertices
    for (int z = 0; z <= zSquares; z++)
      for (int x = 0; x <= xSquares; x++) 
      { 
        waterData.Vertices.Add(new Vector3(x, SEA_LEVEL, z));
        waterData.UVs.Add(new Vector2(x, z));
      }

    // Create triangles
    for (int z = 0; z < zSquares; z++)
    {
      for (int x = 0; x < xSquares; x++)
      {
        int vertIndex = z * (xSquares + 1) + x;

        // First triangle
        waterData.Triangles.Add(vertIndex);
        waterData.Triangles.Add(vertIndex + xSquares + 1);
        waterData.Triangles.Add(vertIndex + 1);

        // Second triangle
        waterData.Triangles.Add(vertIndex + 1);
        waterData.Triangles.Add(vertIndex + xSquares + 1);
        waterData.Triangles.Add(vertIndex + xSquares + 2);

      }
    }

    waterData.Renderer.shadowCastingMode = ShadowCastingMode.Off;
  }

  private void GeneratePortal()
  {
    int portalX = UnityEngine.Random.Range(0, CHUNK_WIDTH/2);
    int portalZ = UnityEngine.Random.Range(0, CHUNK_DEPTH/2);

    int portalWidth = 4;
    int portalHeight = 5;
    int portalDepth = 1;

    int highestY = 0;

    // Sample terrain height in the portal area
    for (int x = portalX; x < portalX + portalWidth; x++)
    {
      for (int z = portalZ; z < portalZ + portalDepth; z++)
      {
        if (x < 0 || x >= CHUNK_WIDTH || z < 0 || z >= CHUNK_DEPTH)
          continue;

        // Find the highest non-empty block
        for (int y = CHUNK_HEIGHT - 1; y >= 0; y--)
        {
          BlockType blockType = GetBlock(x, y, z);
          if (blockType != BlockType.Empty && blockType != BlockType.Water)
          {
            highestY = Mathf.Max(highestY, y + 1); 
            break;
          }
        }
      }
    }

    // make sure it's above water
    highestY = Mathf.Max(highestY, Mathf.CeilToInt(SEA_LEVEL) + 1);
    FlattenPortalArea(portalX, highestY, portalZ, portalWidth, portalDepth);

    // Bottom bar
    for (int x = portalX; x < portalX + portalWidth; x++)
    {
      int index = GetBlockIndex(x, highestY, portalZ);
      blocks[index] = BlockType.Obsidian;
    }

    // Top bar
    for (int x = portalX; x < portalX + portalWidth; x++)
    {
      int index = GetBlockIndex(x, highestY + portalHeight - 1, portalZ);
      blocks[index] = BlockType.Obsidian;
    }

    // Left bar
    for (int y = highestY + 1; y < highestY + portalHeight - 1; y++)
    {
      int index = GetBlockIndex(portalX, y, portalZ);
      blocks[index] = BlockType.Obsidian;
    }

    // Right bar
    for (int y = highestY + 1; y < highestY + portalHeight - 1; y++)
    {
      int index = GetBlockIndex(portalX + portalWidth - 1, y, portalZ);
      blocks[index] = BlockType.Obsidian;
    }

    // Clear the inside of the portal
    for (int x = portalX + 1; x < portalX + portalWidth - 1; x++)
    {
      for (int y = highestY + 1; y < highestY + portalHeight - 1; y++)
      {
        int index = GetBlockIndex(x, y, portalZ);
        blocks[index] = BlockType.Portal;
      }
    }

    if (meshDataByType.TryGetValue(BlockType.Portal, out MeshData portalMeshData))
    {
      CreateQuad(
        new Vector3(portalX + 1, highestY + 1, portalZ + 0.5f),
        new Vector3(portalX + portalWidth - 1, highestY + 1, portalZ + 0.5f),
        new Vector3(portalX + portalWidth - 1, highestY + portalHeight - 1, portalZ + 0.5f),
        new Vector3(portalX + 1, highestY + portalHeight - 1, portalZ + 0.5f),
        portalMeshData
      );
    }
  }

  private void FlattenPortalArea(int startX, int targetY, int startZ, int width, int depth)
  {
    // Extend area
    int extendedStartX = Mathf.Max(0, startX - 1);
    int extendedStartZ = Mathf.Max(0, startZ - 1);
    int extendedEndX = Mathf.Min(CHUNK_WIDTH, startX + width + 1);
    int extendedEndZ = Mathf.Min(CHUNK_DEPTH, startZ + depth + 1);

    // create foundation
    for (int x = extendedStartX; x < extendedEndX; x++)
    {
      for (int z = extendedStartZ; z < extendedEndZ; z++)
      {
        // Build around the target height if needed
        for (int y = targetY-1 ; y > targetY-3; y--)
        {
          int index = GetBlockIndex(x, y, z);

          if (blocks[index] == BlockType.Empty || blocks[index] == BlockType.Water)
            blocks[index] = BlockType.Stone;
        }
      }
    }
  }

  private float[,] GenerateNoiseMap(float scale, float offsetX, float offsetZ)
  {
    float[,] noiseMap = new float[CHUNK_WIDTH, CHUNK_DEPTH];

    for (int x = 0; x < CHUNK_WIDTH; x++)
    {
      for (int z = 0; z < CHUNK_DEPTH; z++)
      {
        float worldX = x + chunkCoordinates.x * CHUNK_WIDTH;
        float worldZ = z + chunkCoordinates.y * CHUNK_DEPTH;

        noiseMap[x, z] = Mathf.PerlinNoise(
            worldX * scale + offsetX,
            worldZ * scale + offsetZ
        );
      }
    }

    return noiseMap;
  }

  private void BuildMeshes()
  {
    for (int x = 0; x < CHUNK_WIDTH; x++)
    {
      for (int y = 0; y < CHUNK_HEIGHT; y++)
      {
        for (int z = 0; z < CHUNK_DEPTH; z++)
        {
          BlockType blockType = GetBlock(x, y, z);

          if (blockType == BlockType.Empty ||
              blockType == BlockType.Water ||
              blockType == BlockType.Portal)
            continue;

          if (!IsBlockVisible(x, y, z))
            continue;

          AddBlockToMesh(x, y, z, blockType);
        }
      }
    }

    foreach (var entry in meshDataByType)
    {
      BlockType blockType = entry.Key;
      MeshData meshData = entry.Value;

      if (meshData.Vertices.Count == 0)
      {
        blockObjects[blockType].SetActive(false);
        continue;
      }

      CreateMesh(meshData.Mesh, meshData.Vertices, meshData.Triangles, meshData.UVs);
      blockObjects[blockType].SetActive(true);
    }
  }

  private void ApplyMaterials()
  {
    if (meshDataByType.TryGetValue(BlockType.Bedrock, out MeshData bedrockData))
      bedrockData.Renderer.material = bedrockMaterial;

    if (meshDataByType.TryGetValue(BlockType.Stone, out MeshData stoneData))
      stoneData.Renderer.material = stoneMaterial;

    if (meshDataByType.TryGetValue(BlockType.Grass, out MeshData grassData))
      grassData.Renderer.material = grassMaterial;

    if (meshDataByType.TryGetValue(BlockType.Dirt, out MeshData dirtData))
      dirtData.Renderer.material = dirtMaterial;

    if (meshDataByType.TryGetValue(BlockType.Snow, out MeshData snowData))
      snowData.Renderer.material = snowMaterial;

    if (meshDataByType.TryGetValue(BlockType.Obsidian, out MeshData obsidianData))
      obsidianData.Renderer.material = obsidianMaterial;

    if (meshDataByType.TryGetValue(BlockType.Portal, out MeshData portalData))
      portalData.Renderer.material = portalMaterial;

    if (meshDataByType.TryGetValue(BlockType.Water, out MeshData waterData))
      waterData.Renderer.material = waterMaterial;
  }

  private bool IsBlockVisible(int x, int y, int z)
  {
    // true if one face is visible
    return
        IsEmpty(x, y - 1, z) || // Bottom
        IsEmpty(x, y + 1, z) || // Top
        IsEmpty(x, y, z - 1) || // Front
        IsEmpty(x, y, z + 1) || // Back
        IsEmpty(x - 1, y, z) || // Left
        IsEmpty(x + 1, y, z);   // Right
  }

  private void AddBlockToMesh(int x, int y, int z, BlockType blockType)
  {
    if (!meshDataByType.TryGetValue(blockType, out MeshData meshData))
      return;

    // Bottom face
    if (IsEmpty(x, y - 1, z))
    {
      CreateQuad(
          new Vector3(x, y, z),
          new Vector3(x, y, z + 1),
          new Vector3(x + 1, y, z + 1),
          new Vector3(x + 1, y, z),
          meshData
      );
    }

    // Top face
    if (IsEmpty(x, y + 1, z))
    {
      CreateQuad(
          new Vector3(x, y + 1, z),
          new Vector3(x + 1, y + 1, z),
          new Vector3(x + 1, y + 1, z + 1),
          new Vector3(x, y + 1, z + 1),
          meshData
      );
    }

    // Front face (z = 0)
    if (IsEmpty(x, y, z - 1))
    {
      CreateQuad(
          new Vector3(x, y, z),
          new Vector3(x + 1, y, z),
          new Vector3(x + 1, y + 1, z),
          new Vector3(x, y + 1, z),
          meshData
      );
    }

    // Back face (z = 1)
    if (IsEmpty(x, y, z + 1))
    {
      CreateQuad(
          new Vector3(x, y, z + 1),
          new Vector3(x, y + 1, z + 1),
          new Vector3(x + 1, y + 1, z + 1),
          new Vector3(x + 1, y, z + 1),
          meshData
      );
    }

    // Left face (x = 0)
    if (IsEmpty(x - 1, y, z))
    {
      CreateQuad(
          new Vector3(x, y, z),
          new Vector3(x, y + 1, z),
          new Vector3(x, y + 1, z + 1),
          new Vector3(x, y, z + 1),
          meshData
      );
    }

    // Right face (x = 1)
    if (IsEmpty(x + 1, y, z))
    {
      CreateQuad(
          new Vector3(x + 1, y, z),
          new Vector3(x + 1, y, z + 1),
          new Vector3(x + 1, y + 1, z + 1),
          new Vector3(x + 1, y + 1, z),
          meshData
      );
    }
  }

  private void CreateQuad(Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3, MeshData meshData)
  {
    int offset = meshData.Vertices.Count;

    meshData.Vertices.Add(v0);
    meshData.Vertices.Add(v1);
    meshData.Vertices.Add(v2);
    meshData.Vertices.Add(v3);

    // First triangle
    meshData.Triangles.Add(offset + 2);
    meshData.Triangles.Add(offset + 1);
    meshData.Triangles.Add(offset);

    // Second triangle
    meshData.Triangles.Add(offset + 3);
    meshData.Triangles.Add(offset + 2);
    meshData.Triangles.Add(offset);

    // UVs
    meshData.UVs.Add(new Vector2(0, 0)); // Bottom-left
    meshData.UVs.Add(new Vector2(1, 0)); // Bottom-right
    meshData.UVs.Add(new Vector2(1, 1)); // Top-right
    meshData.UVs.Add(new Vector2(0, 1)); // Top-left
  }

  private void CreateMesh(Mesh mesh, List<Vector3> vertices, List<int> triangles, List<Vector2> uvs)
  {
    mesh.Clear();
    mesh.vertices = vertices.ToArray();
    mesh.triangles = triangles.ToArray();
    mesh.uv = uvs.ToArray();
    mesh.RecalculateNormals();
  }

  private BlockType GetBlock(int x, int y, int z)
  {
    if (x < 0 || x >= CHUNK_WIDTH || y < 0 || y >= CHUNK_HEIGHT || z < 0 || z >= CHUNK_DEPTH)
      return BlockType.Empty;

    return blocks[GetBlockIndex(x, y, z)];
  }

  private int GetBlockIndex(int x, int y, int z)
  {
    return (x * CHUNK_HEIGHT * CHUNK_DEPTH) + (y * CHUNK_DEPTH) + z;
  }

  private bool IsEmpty(int x, int y, int z)
  {
    if (x < 0 || x >= CHUNK_WIDTH || y < 0 || y >= CHUNK_HEIGHT || z < 0 || z >= CHUNK_DEPTH)
      return true;

    return GetBlock(x, y, z) == BlockType.Empty || GetBlock(x, y, z) == BlockType.Portal;
  }
}