using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

public class WorldBuilder : MonoBehaviour
{
  public GameObject chunkPrefab;
  public GameObject playerPrefab;
  public int2 chunkCoordRange;
  public int renderDistance;
  public int immediateRange;
  public float priorityThreshold;
  public float visibiltyThreshold;

  private int maxLoadedChunks = 1000;
  private Transform playerTransform;
  private Transform camTransform;
  private Vector3 lastPlayerPosition;
  private Vector3 lastCamForward;
  private int2 currentChunkPos;

  private readonly HashSet<int2> loadedChunks = new HashSet<int2> ();
  private readonly HashSet<int2> immediateChunksToLoad = new HashSet<int2>();
  private readonly List<ChunkPriorityEntry> chunkPriorities = new List<ChunkPriorityEntry>(256);
  private readonly Queue<int2> chunksToCreate = new Queue<int2>();
  private readonly Queue<int2> chunksToDestroy = new Queue<int2>();

  // Struct to hold chunk priority information
  private struct ChunkPriorityEntry
  {
    public int2 coordinates;
    public float priority;
    public bool isLoaded;

    public ChunkPriorityEntry(int2 coords, float prio, bool loaded)
    {
      coordinates = coords;
      priority = prio;
      isLoaded = loaded;
    }
  }
  void Start()
  {
    // spawn player at Random position within the range
    int x = UnityEngine.Random.Range(chunkCoordRange.x, chunkCoordRange.y);
    int y = UnityEngine.Random.Range(chunkCoordRange.x, chunkCoordRange.y);
    GameObject player = Instantiate(playerPrefab);
    player.transform.position = new Vector3(x * Chunk.CHUNK_WIDTH, 60, y * Chunk.CHUNK_DEPTH);
    playerTransform = player.transform;
    camTransform = CameraSwitcher.EnabledCamera.transform;
    maxLoadedChunks = (renderDistance * renderDistance) *2;

    lastPlayerPosition = playerTransform.position;
    lastCamForward = camTransform.forward;
    currentChunkPos = GetChunkPosFromWorldPos(playerTransform.position);
  }

  void Update()
  {
    camTransform = CameraSwitcher.EnabledCamera.transform;

    // Only update player position if moved significantly
    if (Vector3.Distance(lastPlayerPosition, playerTransform.position) > 0.5f ||
        Vector3.Angle(lastCamForward, camTransform.forward) > 5f)
    {
      lastPlayerPosition = playerTransform.position;
      lastCamForward = camTransform == null ? playerTransform.forward : camTransform.forward;

      int2 playerChunkPos = GetChunkPosFromWorldPos(playerTransform.position);
      if (!currentChunkPos.Equals(playerChunkPos))
      {
        currentChunkPos = playerChunkPos;

        if (!loadedChunks.Contains(currentChunkPos))
        {
          chunksToCreate.Enqueue(currentChunkPos);
        }

      }
    }

    UpdateLoadedChunks();
    ExecuteOperations();
  }

  void ExecuteOperations()
  {
    // Destroy
    while (chunksToDestroy.Count > 0)
    {
      int2 chunkCoord = chunksToDestroy.Dequeue();
      if (loadedChunks.Contains(chunkCoord) && !immediateChunksToLoad.Contains(chunkCoord))
        UnloadChunk(chunkCoord);
    }

    // Create
    while (chunksToCreate.Count > 0)
    {
      int2 chunkCoord = chunksToCreate.Dequeue();
      if (!loadedChunks.Contains(chunkCoord))
        CreateChunk(chunkCoord);
    }
  }

  void UpdateLoadedChunks()
  {
    chunkPriorities.Clear();
    immediateChunksToLoad.Clear();

    for (int x = -immediateRange; x <= immediateRange; x++)
    {
      for (int z = -immediateRange; z <= immediateRange; z++)
      {
        int2 chunkCoord = new int2(currentChunkPos.x + x, currentChunkPos.y + z);
        immediateChunksToLoad.Add(chunkCoord);

        float priority = x == 0 && z == 0 ? 101f : 100f;
        chunkPriorities.Add(new ChunkPriorityEntry(chunkCoord, priority, false));
      }
    }

    // update loaded chnunks' priorities
    foreach (int2 coords in loadedChunks)
    {
      // skip immediate
      if (coords.Equals(currentChunkPos) ||
          immediateChunksToLoad.Contains(coords))
      { continue; }

      float priority = CalculateChunkPriority(coords);
      chunkPriorities.Add(new ChunkPriorityEntry(coords, priority, true));
    }

    int chunksAdded = 0;
    
    // Iterate through render distance square and filter euclidian distance
    for (int x = -renderDistance; x <= renderDistance; x++)
    {
      for (int z = -renderDistance; z <= renderDistance; z++)
      {
        // euclidian distance
        float distSq = x * x + z * z;
        
        // comparing squares avoids square root
        if (distSq > renderDistance * renderDistance)
          continue;
          
        int2 chunkCoord = new int2(currentChunkPos.x + x, currentChunkPos.y + z);
        if (immediateChunksToLoad.Contains(chunkCoord))
          continue;
          
        float visibility = GetChunkVisibility(chunkCoord);
        if (visibility > visibiltyThreshold)
          ProcessPotentialChunk(chunkCoord, ref chunksAdded);
        
        if (chunksAdded >= maxLoadedChunks)
          break;
      }
      
      if (chunksAdded >= maxLoadedChunks)
        break;
    }

    // Sort priorities
    chunkPriorities.Sort((a, b) => b.priority.CompareTo(a.priority));

    ProcessChunkQueue();
  }

  private bool ProcessPotentialChunk(int2 chunkCoord, ref int chunksAdded)
  {
    if (immediateChunksToLoad.Contains(chunkCoord))
      return false;

    float priority = CalculateChunkPriority(chunkCoord);

    if (priority > priorityThreshold)
    {
      chunkPriorities.Add(new ChunkPriorityEntry(chunkCoord, priority, false));
      chunksAdded++;
      return true;
    }

    return false;
  }

  void ProcessChunkQueue()
  {
    List<ChunkPriorityEntry> unloadCandidates = new List<ChunkPriorityEntry>();
    List<ChunkPriorityEntry> loadCandidates = new List<ChunkPriorityEntry>();

    foreach (var entry in chunkPriorities)
    {
      // handled separately
      if (immediateChunksToLoad.Contains(entry.coordinates))
        continue;
        
      if (entry.isLoaded)
      {
        if (entry.coordinates.Equals(currentChunkPos))
          continue;

        // Add as potential unload candidate
        unloadCandidates.Add(entry);
      }
      else
      {
        if (entry.priority >= priorityThreshold)
        {
          loadCandidates.Add(entry);
        }
      }
    }

    foreach (var chunkCoord in immediateChunksToLoad)
    {
      if (!loadedChunks.Contains(chunkCoord))
        chunksToCreate.Enqueue(chunkCoord);
    }

    // sort by priority
    unloadCandidates.Sort((a, b) => a.priority.CompareTo(b.priority));

    foreach (var entry in loadCandidates)
    {
      if (loadedChunks.Count + chunksToCreate.Count - chunksToDestroy.Count < maxLoadedChunks)
      {
        chunksToCreate.Enqueue(entry.coordinates);
        continue;
      }

      // swap chunks if full
      if (unloadCandidates.Count > 0)
      {
        var lowestPriorityChunk = unloadCandidates[0];
        unloadCandidates.RemoveAt(0);

        if (entry.priority > lowestPriorityChunk.priority &&
            !immediateChunksToLoad.Contains(lowestPriorityChunk.coordinates))
        {
          chunksToDestroy.Enqueue(lowestPriorityChunk.coordinates);
          chunksToCreate.Enqueue(entry.coordinates);
        }
      }
      else break;
    }

    // Unload low priority chunks
    foreach (var entry in unloadCandidates)
    {
      if (!immediateChunksToLoad.Contains(entry.coordinates) && entry.priority < priorityThreshold)
        chunksToDestroy.Enqueue(entry.coordinates);
    }
  }

  float CalculateChunkPriority(int2 chunkCoord)
  {
    if (chunkCoord.Equals(currentChunkPos))
      return 101f;


    // Calculate Euclidean distance squared
    float distSq = (chunkCoord.x - currentChunkPos.x) * (chunkCoord.x - currentChunkPos.x) + 
                  (chunkCoord.y - currentChunkPos.y) * (chunkCoord.y - currentChunkPos.y);
    float dotProduct = GetChunkVisibility(chunkCoord);

    // If chunk is outside view or too far send it to purgatory
    if (dotProduct < visibiltyThreshold || distSq > renderDistance * renderDistance)
      return 0f;

    float viewingAngleFactor = Mathf.Max(visibiltyThreshold, dotProduct) + 1;

    return Mathf.Pow(viewingAngleFactor, 3);
  }

  private int2 GetChunkPosFromWorldPos(Vector3 worldPos)
  {
    return new int2(
        Mathf.FloorToInt(worldPos.x / Chunk.CHUNK_WIDTH),
        Mathf.FloorToInt(worldPos.z / Chunk.CHUNK_DEPTH)
    );
  }

  private float GetChunkVisibility(int2 chunkCoord)
  {
    Vector3 chunkCenterWorld = new Vector3(
        chunkCoord.x * Chunk.CHUNK_WIDTH + Chunk.CHUNK_WIDTH / 2,
        camTransform.position.y,
        chunkCoord.y * Chunk.CHUNK_DEPTH + Chunk.CHUNK_DEPTH / 2
    );

    Vector3 directionToChunk = chunkCenterWorld - playerTransform.position;
    float distance = Mathf.Pow(directionToChunk.sqrMagnitude, .5f);

    Vector3 dirNormalized = directionToChunk.normalized;

    // dot product
    return Vector3.Dot(camTransform.forward, dirNormalized);
  }

  private void CreateChunk(int2 chunkCoordinates)
  {
    if (loadedChunks.Contains(chunkCoordinates))
      return;


    GameObject chunkObject = Instantiate(chunkPrefab);
    chunkObject.name = $"Chunk_{chunkCoordinates.x}_{chunkCoordinates.y}";
    Chunk chunk = chunkObject.GetComponent<Chunk>();

    if (chunkCoordinates.x % 10 == 0 || chunkCoordinates.y % 10 == 0)
      chunk.GenerateChunk(chunkCoordinates, true);
    else
      chunk.GenerateChunk(chunkCoordinates, false);

    loadedChunks.Add(chunkCoordinates);
    Debug.Log($"Created chunk at {chunkCoordinates}");
  }

  private void UnloadChunk(int2 chunkCoordinates)
  {
    if (loadedChunks.Contains(chunkCoordinates))
    {
      Destroy(GameObject.Find($"Chunk_{chunkCoordinates.x}_{chunkCoordinates.y}"));
      loadedChunks.Remove(chunkCoordinates);

      Debug.Log($"Unloaded chunk at {chunkCoordinates}");
    }
  }
}