using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

enum BlockType{
  empty, 
  bedrock,
  stone,
  dirt,
  water
}

[RequireComponent(typeof(MeshFilter))]
public class Chunk : MonoBehaviour
{
  public const int CHUNK_WIDTH = 32;
  public const int CHUNK_HEIGHT = 128;
  public const int CHUNK_DEPTH = 32;

  public Material bedrockMaterial;
  public Material stoneMaterial;
  public Material dirtMaterial;
  public Material waterMaterial;

  int2 chunkCoordinates;
  BlockType[][][] blocks;

  Mesh bedrockMesh;
  MeshRenderer bedrockMR;
  List<Vector3> bedrockVertices;
  List<int> bedrockTriangles;
  List<Vector2> bedrockUVs;

  Mesh stoneMesh;
  MeshRenderer stoneMR;
  List<Vector3> stoneVertices;
  List<int> stoneTriangles;
  List<Vector2> stoneUVs;

  private void Awake()
  {
    bedrockMesh = GameObject.Find("Bedrock").GetComponent<MeshFilter>().mesh;
    bedrockMR = GameObject.Find("Bedrock").GetComponent<MeshRenderer>();
    bedrockVertices = new List<Vector3>();
    bedrockTriangles = new List<int>();
    bedrockUVs = new List<Vector2>();

    stoneMesh = GameObject.Find("Stone").GetComponent<MeshFilter>().mesh;
    stoneMR = GameObject.Find("Stone").GetComponent<MeshRenderer>();
    stoneVertices = new List<Vector3>();
    stoneTriangles = new List<int>();
    stoneUVs = new List<Vector2>();
  }

  private void Start()
  {
    if (bedrockMaterial == null) {
      Debug.Log("bedrock material not assigned");
    }

    if (stoneMaterial == null) {
      Debug.Log("stone material not assigned");
    }

    initializeBlocks();
    generateChunk();
    CreateMesh(bedrockMesh, bedrockVertices, bedrockTriangles, bedrockUVs);
    CreateMesh(stoneMesh, stoneVertices, stoneTriangles, stoneUVs);

    bedrockMR.material = bedrockMaterial;
    stoneMR.material = stoneMaterial;
  }

  void initializeBlocks()
  {
    blocks = new BlockType[CHUNK_WIDTH][][];

    for (int x = 0; x < CHUNK_WIDTH; x++)
    {
      blocks[x] = new BlockType[CHUNK_HEIGHT][]; 
      for (int y = 0; y < CHUNK_HEIGHT; y++)
      {
        blocks[x][y] = new BlockType[CHUNK_DEPTH];
        for (int z = 0; z < CHUNK_DEPTH; z++)
        {
          if (y < UnityEngine.Random.Range(1,5)) 
            blocks[x][y][z] = BlockType.bedrock;
          else 
            blocks[x][y][z] = getBlock(x, y, z);
        }
      }
    }
  }
  BlockType getBlock(int x, int y, int z)
  {
    int baseSurface = 32;
    float scale1 = .03f;
    float scale2 = .06f;
    float scale3 = .12f;
    float amplitude1 = 24f;
    float amplitude2 = 12f;
    float amplitude3 = 6f;

    float surfaceY = Mathf.PerlinNoise(x * scale1, z * scale1) * amplitude1;
    surfaceY += Mathf.PerlinNoise(x * scale2, z * scale2) * amplitude2;
    surfaceY += Mathf.PerlinNoise(x * scale3, z * scale3) * amplitude3;
    return (y < surfaceY + baseSurface) ? BlockType.stone : BlockType.empty; 
  }

  void generateChunk()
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
