using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

public class ChunkManager : MonoBehaviour
{
  public GameObject chunkPrefab;
  public GameObject playerPrefab;
  public int renderDistance;
  public int2 chunkCoordRange;
  public int maxLoadedChunks;
  public float priorityUpdateInterval = 0.2f;
  public float viewAngleWeight = 3.0f;
  public Transform playerTransform;
  public Transform camTransform;
  public float minPriorityThreshold;
  public float visibiltyThreshold;

  private Dictionary<int2, Chunk> loadedChunks = new Dictionary<int2, Chunk>();
  private List<ChunkPriorityEntry> chunkPriorities = new List<ChunkPriorityEntry>(256); // Pre-allocate capacity
  private int2 currentChunkPos;
  private float timeSinceLastPriorityUpdate = 0;

  private Vector3 lastPlayerPosition;
  private Vector3 lastCamForward;
  private HashSet<int2> immediateChunksToLoad = new HashSet<int2>();
  private Queue<int2> chunksToCreate = new Queue<int2>();
  private Queue<int2> chunksToDestroy = new Queue<int2>();

  // Structure to hold chunk priority information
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

    // Cache initial values
    lastPlayerPosition = playerTransform.position;
    lastCamForward = camTransform.forward;

    // Create initial chunk
    currentChunkPos = GetChunkPosFromWorldPos(playerTransform.position);
    CreateChunk(currentChunkPos);

    // Load First round of chunks
    UpdateLoadedChunks();
  }

  void Update()
  {
    camTransform = CameraSwitcher.EnabledCamera.transform;

    // Only update player position if moved significantly
    if (Vector3.Distance(lastPlayerPosition, playerTransform.position) > 0.5f ||
        Vector3.Angle(lastCamForward, camTransform.forward) > 5f)
    {
      // Update cached values
      lastPlayerPosition = playerTransform.position;
      lastCamForward = camTransform == null ? playerTransform.forward : camTransform.forward;

      // if player moved to a new chunk, immediatly load it
      int2 playerChunkPos = GetChunkPosFromWorldPos(playerTransform.position);
      if (!currentChunkPos.Equals(playerChunkPos))
      {
        currentChunkPos = playerChunkPos;

        if (!loadedChunks.ContainsKey(currentChunkPos))
        {
          chunksToCreate.Enqueue(currentChunkPos);
        }

        // Reset timer
        timeSinceLastPriorityUpdate = priorityUpdateInterval;
      }
    }

    timeSinceLastPriorityUpdate += Time.deltaTime;
    if (timeSinceLastPriorityUpdate >= priorityUpdateInterval)
    {
      timeSinceLastPriorityUpdate = 0;
      UpdateLoadedChunks();
      executeOperations();
    }
  }

  void executeOperations()
  {
    // Destroy
    while (chunksToDestroy.Count > 0)
    {
      int2 chunkCoord = chunksToDestroy.Dequeue();
      if (loadedChunks.ContainsKey(chunkCoord))
      {
        UnloadChunk(chunkCoord);
      }
    }

    // Create
    while (chunksToCreate.Count > 0)
    {
      int2 chunkCoord = chunksToCreate.Dequeue();
      if (!loadedChunks.ContainsKey(chunkCoord))
      {
        CreateChunk(chunkCoord);
      }
    }
  }

  void UpdateLoadedChunks()
  {
    chunkPriorities.Clear();
    immediateChunksToLoad.Clear();

    // Ensure immediate chunks around player are considered with high priority
    int immediateRange = 1;
    for (int x = -immediateRange; x <= immediateRange; x++)
    {
      for (int z = -immediateRange; z <= immediateRange; z++)
      {
        int2 chunkCoord = new int2(currentChunkPos.x + x, currentChunkPos.y + z);

        // Skip already loaded chunks
        if (loadedChunks.ContainsKey(chunkCoord))
          continue;

        // Add to set of immediate chunks to load
        immediateChunksToLoad.Add(chunkCoord);

        // Force high priority for immediate chunks
        float priority = x == 0 && z == 0 ? float.MaxValue : 100f;
        chunkPriorities.Add(new ChunkPriorityEntry(chunkCoord, priority, false));
      }
    }

    // Calculate priorities for currently loaded chunks
    foreach (int2 coords in loadedChunks.Keys)
    {
      // Skip recalculating priority for chunks we know we'll keep
      if (coords.Equals(currentChunkPos) ||
          Mathf.Abs(coords.x - currentChunkPos.x) <= immediateRange &&
          Mathf.Abs(coords.y - currentChunkPos.y) <= immediateRange)
      { continue; }

      float priority = CalculateChunkPriority(coords);
      chunkPriorities.Add(new ChunkPriorityEntry(coords, priority, true));
    }

    // Optimized approach for potential chunks to load:
    int searchRange = renderDistance;
    int chunksAdded = 0;
    int maxCandidates = (int)Mathf.Pow(renderDistance * 2, 2); // Cap candidate chunks to avoid excessive calculations

    // Search in expanding rings to prioritize closer chunks
    for (int ring = immediateRange + 1; ring <= searchRange; ring++)
    {
      // Process top and bottom rows of the ring
      for (int x = -ring; x <= ring; x++)
      {
        // Top row
        int2 topRow = new int2(currentChunkPos.x + x, currentChunkPos.y - ring);
        if (getChunkVisibility(topRow) > visibiltyThreshold)
          ProcessPotentialChunk(topRow, ref chunksAdded);

        // Bottom row
        int2 botRow = new int2(currentChunkPos.x + x, currentChunkPos.y + ring);
        if (getChunkVisibility(botRow) > visibiltyThreshold)
          ProcessPotentialChunk(botRow, ref chunksAdded);

        if (chunksAdded >= maxCandidates) break;
      }
      if (chunksAdded >= maxCandidates) break;

      // Process left and right columns of the ring (excluding corners which we've already done)
      for (int z = -ring + 1; z < ring; z++)
      {
        // Left column
        int2 leftCol = new int2(currentChunkPos.x - ring, currentChunkPos.y + z);
        if (getChunkVisibility(leftCol) > visibiltyThreshold)
          ProcessPotentialChunk(leftCol, ref chunksAdded);

        // Right column
        int2 rightCol = new int2(currentChunkPos.x + ring, currentChunkPos.y + z);
        if (getChunkVisibility(rightCol) > visibiltyThreshold)
          ProcessPotentialChunk(rightCol, ref chunksAdded);

        if (chunksAdded >= maxCandidates) break;
      }
      if (chunksAdded >= maxCandidates) break;
    }

    // Sort by priority (highest first)
    chunkPriorities.Sort((a, b) => b.priority.CompareTo(a.priority));

    // Process chunks that need to be loaded/unloaded
    ProcessChunkQueue();
  }

  private bool ProcessPotentialChunk(int2 chunkCoord, ref int chunksAdded)
  {
    // Skip already loaded chunks and immediate chunks we already processed
    if (loadedChunks.ContainsKey(chunkCoord) || immediateChunksToLoad.Contains(chunkCoord))
      return false;

    float priority = CalculateChunkPriority(chunkCoord);

    // Only consider chunks with sufficient priority
    if (priority > minPriorityThreshold)
    {
      chunkPriorities.Add(new ChunkPriorityEntry(chunkCoord, priority, false));
      chunksAdded++;
      return true;
    }

    return false;
  }

  void ProcessChunkQueue()
  {
    // Separate loaded and unloaded chunks for processing
    List<ChunkPriorityEntry> unloadCandidates = new List<ChunkPriorityEntry>();
    List<ChunkPriorityEntry> loadCandidates = new List<ChunkPriorityEntry>();

    foreach (var entry in chunkPriorities)
    {
      if (entry.isLoaded)
      {
        // Skip the player's current chunk - never unload it
        if (entry.coordinates.Equals(currentChunkPos))
          continue;

        // Add as potential unload candidate
        unloadCandidates.Add(entry);
      }
      else
      {
        // Check priority threshold for potential load candidates
        bool isImmediateNeighbor = immediateChunksToLoad.Contains(entry.coordinates);
        if (isImmediateNeighbor || entry.priority >= minPriorityThreshold)
        {
          loadCandidates.Add(entry);
        }
      }
    }

    // Sort unload candidates by ascending priority (lowest first - these get unloaded first)
    unloadCandidates.Sort((a, b) => a.priority.CompareTo(b.priority));

    // First, directly load immediate chunks (top priority)
    foreach (var chunkCoord in immediateChunksToLoad)
    {
      if (!loadedChunks.ContainsKey(chunkCoord))
      {
        chunksToCreate.Enqueue(chunkCoord);
      }
    }

    // Now handle rest of the chunks
    foreach (var entry in loadCandidates)
    {
      // Skip immediate chunks as we already processed them
      if (immediateChunksToLoad.Contains(entry.coordinates))
        continue;

      // If we're under the chunk limit, just add the chunk
      if (loadedChunks.Count + chunksToCreate.Count < maxLoadedChunks)
      {
        chunksToCreate.Enqueue(entry.coordinates);
        continue;
      }

      // Otherwise, we need to swap with a lower priority chunk if possible
      if (unloadCandidates.Count > 0)
      {
        // Get the lowest priority chunk
        var lowestPriorityChunk = unloadCandidates[0];
        unloadCandidates.RemoveAt(0);

        // Unload it and load the new one
        chunksToDestroy.Enqueue(lowestPriorityChunk.coordinates);
        chunksToCreate.Enqueue(entry.coordinates);
      }
      else
      {
        // No more chunks to swap, we're done
        break;
      }
    }

    // Unload low priority chunks
    foreach (var entry in unloadCandidates)
    {
      if (entry.priority < minPriorityThreshold)
      {
        chunksToDestroy.Enqueue(entry.coordinates);
      }
      else
      {
        break;
      }
    }
  }

  float CalculateChunkPriority(int2 chunkCoord)
  {
    // The chunk the player is standing on always gets maximum priority
    if (chunkCoord.Equals(currentChunkPos))
      return 101f;

    float dotProduct = getChunkVisibility(chunkCoord);
    float viewingAngleFactor = Mathf.Max(visibiltyThreshold, dotProduct) + 2;

    // If chunk is outside view send it to purgatory
    if (dotProduct < visibiltyThreshold)
      return 0f;

    // return final priority calculation
    return Mathf.Pow(viewingAngleFactor,3) * viewAngleWeight;
  }

  private int2 GetChunkPosFromWorldPos(Vector3 worldPos)
  {
    return new int2(
        Mathf.FloorToInt(worldPos.x / Chunk.CHUNK_WIDTH),
        Mathf.FloorToInt(worldPos.z / Chunk.CHUNK_DEPTH)
    );
  }

  private float getChunkVisibility(int2 chunkCoord)
  {
    Vector3 chunkCenterWorld = new Vector3(
        chunkCoord.x * Chunk.CHUNK_WIDTH + Chunk.CHUNK_WIDTH / 2,
        camTransform.position.y, // Match cameraheight for more accurate directional priority
        chunkCoord.y * Chunk.CHUNK_DEPTH + Chunk.CHUNK_DEPTH / 2
    );

    Vector3 directionToChunk = chunkCenterWorld - playerTransform.position;
    float sqrDistance = directionToChunk.sqrMagnitude; // Faster than .magnitude

    // Calculate view angle factor (how much the chunk is in front of the player)
    float invDist = 1f / Mathf.Sqrt(sqrDistance);
    Vector3 dirNormalized = directionToChunk * invDist;

    // dot product
    return Vector3.Dot(camTransform.forward, dirNormalized);
  }

  private void CreateChunk(int2 chunkCoordinates)
  {
    // Skip if already exists
    if (loadedChunks.ContainsKey(chunkCoordinates))
      return;

    GameObject chunkObject = Instantiate(chunkPrefab);
    chunkObject.name = $"Chunk_{chunkCoordinates.x}_{chunkCoordinates.y}";
    Chunk chunk = chunkObject.GetComponent<Chunk>();
    chunk.GenerateChunk(chunkCoordinates);

    loadedChunks.Add(chunkCoordinates, chunk);
    Debug.Log($"Created chunk at {chunkCoordinates}");
  }

  private void UnloadChunk(int2 chunkCoordinates)
  {
    if (loadedChunks.TryGetValue(chunkCoordinates, out Chunk chunk))
    {
      Destroy(chunk.gameObject);
      loadedChunks.Remove(chunkCoordinates);

      Debug.Log($"Unloaded chunk at {chunkCoordinates}");
    }
  }
}