using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

public class ChunkManager : MonoBehaviour
{
  public GameObject chunkPrefab;
  public int renderDistance;
  public int2 range;

  Dictionary<int2, Chunk> loadedChunks;
  private int2 currentChunkPos;

  void Start()
  {
    loadedChunks = new Dictionary<int2, Chunk>();

    int x = UnityEngine.Random.Range(range.x, range.y);
    int y = UnityEngine.Random.Range(range.x, range.y);
    GenerateChunkAroundPosition(new(x,y));      
  }

  void GenerateChunkAroundPosition(int2 centerChunkPos)
  {
    currentChunkPos = centerChunkPos;

    for (int x = -renderDistance; x < renderDistance; x++)
    {
      for (int y = -renderDistance; y < renderDistance; y++)
      {
        int2 chunkCoord = new(currentChunkPos.x + x, currentChunkPos.y + y);

        if (!loadedChunks.ContainsKey(chunkCoord))
        {
          CreateChunk(chunkCoord);
        }
      }
    }

  }

  private void CreateChunk(int2 chunkCoordinates)
  {
    Debug.Log(chunkCoordinates);
    GameObject chunkObject = Instantiate(chunkPrefab);
    chunkObject.name = $"Chunk_{chunkCoordinates.x}_{chunkCoordinates.y}";

    Chunk chunk = chunkObject.GetComponent<Chunk>();
    chunk.GenerateChunk(chunkCoordinates);

    loadedChunks.Add(chunkCoordinates, chunk);
  }

}
