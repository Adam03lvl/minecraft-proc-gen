using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

enum BlockType{
  empty, 
  bedrock,
  stone,
  grass,
  dirt,
  snow,
  water
}

public class Chunk : MonoBehaviour
{
  public const int CHUNK_WIDTH = 32;
  public const int CHUNK_HEIGHT = 256;
  public const int CHUNK_DEPTH = 32;

  public Material bedrockMaterial;
  public Material stoneMaterial;
  public Material grassMaterial;
  public Material dirtMaterial;
  public Material snowMaterial;
  public Material waterMaterial;

  private int2 chunkCoordinates;
  BlockType[][][] blocks;

  GameObject bedrock;
  Mesh bedrockMesh;
  MeshRenderer bedrockMR;
  List<Vector3> bedrockVertices;
  List<int> bedrockTriangles;
  List<Vector2> bedrockUVs;

  GameObject stone;
  Mesh stoneMesh;
  MeshRenderer stoneMR;
  List<Vector3> stoneVertices;
  List<int> stoneTriangles;
  List<Vector2> stoneUVs;

  GameObject grass;
  Mesh grassMesh;
  MeshRenderer grassMR;
  List<Vector3> grassVertices;
  List<int> grassTriangles;
  List<Vector2> grassUVs;

  GameObject dirt;
  Mesh dirtMesh;
  MeshRenderer dirtMR;
  List<Vector3> dirtVertices;
  List<int> dirtTriangles;
  List<Vector2> dirtUVs;

  GameObject snow;
  Mesh snowMesh;
  MeshRenderer snowMR;
  List<Vector3> snowVertices;
  List<int> snowTriangles;
  List<Vector2> snowUVs;

  private void Awake()
  {
    bedrock = new GameObject("Bedrock");
    bedrock.transform.parent = transform;
    bedrockMesh = bedrock.AddComponent<MeshFilter>().mesh;
    bedrockMR = bedrock.AddComponent<MeshRenderer>();
    bedrockVertices = new List<Vector3>();
    bedrockTriangles = new List<int>();
    bedrockUVs = new List<Vector2>();

    stone = new GameObject("Stone");
    stone.transform.parent = transform;
    stoneMesh = stone.AddComponent<MeshFilter>().mesh;
    stoneMR = stone.AddComponent<MeshRenderer>();
    stoneVertices = new List<Vector3>();
    stoneTriangles = new List<int>();
    stoneUVs = new List<Vector2>();

    grass = new GameObject("Grass");
    grass.transform.parent = transform;
    grassMesh = grass.AddComponent<MeshFilter>().mesh;
    grassMR = grass.AddComponent<MeshRenderer>();
    grassVertices = new List<Vector3>();
    grassTriangles = new List<int>();
    grassUVs = new List<Vector2>();

    dirt = new GameObject("Dirt");
    dirt.transform.parent = transform;
    dirtMesh = dirt.AddComponent<MeshFilter>().mesh;
    dirtMR = dirt.AddComponent<MeshRenderer>();
    dirtVertices = new List<Vector3>();
    dirtTriangles = new List<int>();
    dirtUVs = new List<Vector2>();

    snow = new GameObject("Snow");
    snow.transform.parent = transform;
    snowMesh = snow.AddComponent<MeshFilter>().mesh;
    snowMR = snow.AddComponent<MeshRenderer>();
    snowVertices = new List<Vector3>();
    snowTriangles = new List<int>();
    snowUVs = new List<Vector2>();
  }

  private void Start()
  {
    if (bedrockMaterial == null) {
      Debug.Log("bedrock material not assigned");
    }

    if (stoneMaterial == null) {
      Debug.Log("stone material not assigned");
    }

    if (grassMaterial == null) {
      Debug.Log("grass material not assigned");
    }

    if (dirtMaterial == null) {
      Debug.Log("dirt material not assigned");
    }

    if (snowMaterial == null) {
      Debug.Log("snow material not assigned");
    }
  }

  public void GenerateChunk(int2 coordinates)
  {
    chunkCoordinates = coordinates;

    transform.position = new(
      chunkCoordinates.x * CHUNK_WIDTH,
      0,
      chunkCoordinates.y * CHUNK_DEPTH
    );

    blocks = new BlockType[CHUNK_WIDTH][][];

    for (int x = 0; x < CHUNK_WIDTH; x++)
    {
      blocks[x] = new BlockType[CHUNK_HEIGHT][];
      for (int y = 0; y < CHUNK_HEIGHT; y++)
      {
        blocks[x][y] = new BlockType[CHUNK_DEPTH];
        for (int z = 0; z < CHUNK_DEPTH; z++)
        {
          if (y < UnityEngine.Random.Range(1, 10))
            blocks[x][y][z] = BlockType.bedrock;
          else
            blocks[x][y][z] = getBlock(x, y, z);
        }
      }
    }

    renderChunk();
    CreateMesh(bedrockMesh, bedrockVertices, bedrockTriangles, bedrockUVs);
    CreateMesh(stoneMesh, stoneVertices, stoneTriangles, stoneUVs);
    CreateMesh(grassMesh, grassVertices, grassTriangles, grassUVs);
    CreateMesh(dirtMesh, dirtVertices, dirtTriangles, dirtUVs);
    CreateMesh(snowMesh, snowVertices, snowTriangles, snowUVs);

    bedrockMR.material = bedrockMaterial;
    stoneMR.material = stoneMaterial;
    grassMR.material = grassMaterial;
    dirtMR.material = dirtMaterial;
    snowMR.material = snowMaterial;
  }

  BlockType getBlock(int x, int y, int z)
  {
    // convert to world coordinates
    float worldX = x + chunkCoordinates.x * CHUNK_WIDTH;
    float worldZ = z + chunkCoordinates.y * CHUNK_DEPTH;

    // different Noises
    float scale = 0.005f;
    float continentalnessNoise = Mathf.PerlinNoise(worldX * scale, worldZ * scale);
    float erosionNoise = Mathf.PerlinNoise(worldX * scale + 500f, worldZ * scale + 500f);
    float rockyNoise = Mathf.PerlinNoise(worldX * scale + 250, worldZ * scale + 250);
    float moistureNoise = Mathf.PerlinNoise(worldX * scale + 250, worldZ * scale + 250);
    float tempNoise = Mathf.PerlinNoise(worldX * scale + 500, worldZ * scale + 500);

    // Splines for Coninentalness
    float continentalHeight;
    if (continentalnessNoise < .2f)
      continentalHeight = 30f + continentalnessNoise * 100f; // (30 - 50)
    else if (continentalnessNoise < .5f)
      continentalHeight = 50f + (continentalnessNoise - .2f) * 33.3f; // (50-60)
    else if (continentalnessNoise < .7f)
      continentalHeight = 60f + (continentalnessNoise - .5f) * 300f; // (60-120)
    else if (continentalnessNoise < .8f)
      continentalHeight = 120f; // high flat planes(120)
    else
      continentalHeight = 120f + (continentalnessNoise - .8f) * 400f; // (120 - 200)

    // erosion factor reduces terrain height when
    // erosion noise is high, keep same height if 0
    float erosionFactor = Mathf.Lerp(1f, 0.6f, erosionNoise);

    // 
    float detailScale = 0.03f;
    float microDetailScale = 0.1f;

    float mediumDetails = Mathf.PerlinNoise(worldX * detailScale, worldZ * detailScale) * 15f;
    float smallDetails = Mathf.PerlinNoise(worldX * microDetailScale, worldZ * microDetailScale) * 5f;

    // final terrain height
    float terrainHeight = continentalHeight * erosionFactor + mediumDetails + smallDetails * 0.5f;

    float seaLevel = 50f;
    float snowLevel = 100f;
    float mountainLevel = 120f;

    // Calculate block type based on height and other factors
    if (y <= terrainHeight - 4)
    {
      return BlockType.stone;
    }
    else if (y <= terrainHeight)
    {
      // If statements placed by priority for each height category 

      // Mountains: 120+
      if (y > mountainLevel)
      {
        if (rockyNoise >= .6f)
          return BlockType.stone;

        if (tempNoise <= .2f)
          return BlockType.snow;

        if (moistureNoise >= .8f)
          return BlockType.dirt;

        return BlockType.grass;
      }

      // Snow Heights: 100 - 120
      if (y > snowLevel)
      {
        if (tempNoise <= .3f)
          return BlockType.snow;

        if (rockyNoise >= .8f)
          return BlockType.stone;

        if (moistureNoise >= .8f)
          return BlockType.dirt;

        return BlockType.grass;
      }

      // Under Water: 50- 
      if (y < seaLevel)
      {
        if (rockyNoise >= .6f)
          return BlockType.stone;

        return BlockType.dirt;
      }

      // Rest of surface 50 - 100
      if (rockyNoise >= .7f)
        return BlockType.stone;
      if (moistureNoise >= .7f)
        return BlockType.dirt;
      else
        return BlockType.grass;
    }

    return BlockType.empty;
  }

  void renderChunk()
  {
    for (int x = 0; x < CHUNK_WIDTH; x++)
    {
      for (int y = 0; y < CHUNK_HEIGHT; y++) 
      {
        for(int z = 0;z < CHUNK_DEPTH; z++)
        {
          switch (blocks[x][y][z])
          {
            case BlockType.bedrock:
              createBlock(x, y, z, bedrockVertices, bedrockTriangles, bedrockUVs);
              break;
            case BlockType.stone:
              createBlock(x, y, z, stoneVertices, stoneTriangles, stoneUVs);
              break;
            case BlockType.grass:
              createBlock(x, y, z, grassVertices, grassTriangles, grassUVs);
              break;
            case BlockType.dirt:
              createBlock(x, y, z, dirtVertices, dirtTriangles, dirtUVs);
              break;
            case BlockType.snow:
              createBlock(x, y, z, snowVertices, snowTriangles, snowUVs);
              break;
            default: 
              break;
          }
        }
      } 
    }
  }

  void createBlock(int x, int y, int z, List<Vector3> vertices,
                   List<int> triangles, List<Vector2> uvs)
  {
    // bottom face
    if (y <= 0 || blocks[x][y - 1][z] == BlockType.empty)
    {
      createQuad(
        new Vector3[4] {
          new(x, y, z), new(x, y, z + 1),
          new(x + 1, y, z + 1), new(x + 1, y, z)
        },
        vertices, triangles, uvs
      );
    }

    // Top face
    if (y >= CHUNK_HEIGHT -1 || blocks[x][y + 1][z] == BlockType.empty)
    {
      createQuad(
        new Vector3[4] {
        new (x, y + 1, z), new (x + 1, y + 1, z),
        new (x + 1, y + 1, z + 1), new (x, y + 1, z + 1)
        },
        vertices, triangles, uvs
      );
    }

    // Front face (z = 0)
    if (z <= 0 || blocks[x][y][z-1] == BlockType.empty)
    {
      createQuad(
        new Vector3[4] {
        new (x, y, z), new (x + 1, y, z),
        new (x + 1, y + 1, z), new (x, y + 1, z)
        },
        vertices, triangles, uvs
      );
    }

    // Back face (z = 1)
    if (z >= CHUNK_DEPTH-1 || blocks[x][y][z+1] == BlockType.empty)
    {
      createQuad(
        new Vector3[4] {
        new (x, y, z + 1), new (x, y + 1, z + 1),
        new (x + 1, y + 1, z + 1), new (x + 1, y, z + 1)
        },
        vertices, triangles, uvs
      );
    }

    // Left face (x = 0)
    if (x <= 0 || blocks[x-1][y][z] == BlockType.empty)
    {
      createQuad(
        new Vector3[4] {
        new (x, y, z), new (x, y + 1, z),
        new (x, y + 1, z + 1), new (x, y, z + 1)
        },
        vertices, triangles, uvs
      );
    }

    // Right face (x = 1)
    if (x >= CHUNK_WIDTH-1 || blocks[x+1][y][z] == BlockType.empty)
    {
      createQuad(
        new Vector3[4] {
        new (x + 1, y, z), new (x + 1, y, z + 1),
        new (x + 1, y + 1, z + 1), new (x + 1, y + 1, z)
        },
        vertices, triangles, uvs
      );
    }
  }

  void createQuad(Vector3[] quadVertices, List<Vector3> vertices, 
                  List<int> triangles, List<Vector2> uvs)
  {
    int offset = vertices.Count;

    vertices.Add(quadVertices[0]);
    vertices.Add(quadVertices[1]);
    vertices.Add(quadVertices[2]);
    vertices.Add(quadVertices[3]);
    
    triangles.Add(offset + 2);
    triangles.Add(offset + 1);
    triangles.Add(offset);
    
    triangles.Add(offset + 3);
    triangles.Add(offset + 2);
    triangles.Add(offset);
    
    uvs.Add(new Vector2(0, 0)); // Bottom-left
    uvs.Add(new Vector2(1, 0)); // Bottom-right
    uvs.Add(new Vector2(1, 1)); // Top-right
    uvs.Add(new Vector2(0, 1)); // Top-left
  }

  void CreateMesh(Mesh mesh, List<Vector3> vertices, 
                  List<int> triangles, List<Vector2> uvs)
  {
    mesh.Clear();
    mesh.vertices = vertices.ToArray();
    mesh.triangles = triangles.ToArray();
    mesh.uv = uvs.ToArray();
    mesh.RecalculateNormals();
  }
}
