using System;
using NaughtyAttributes;
using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using Unity.AI.Navigation;
using Random = UnityEngine.Random;

public class DungeonGenerator : MonoBehaviour
{
    [Header("Generation Settings")]
    [SerializeField] private RectInt roomBounds = new RectInt(0, 0, 100, 50);
    [SerializeField][Min(0)] private int overlapSize;
    [SerializeField][Min(0)] private int minSize;
    [SerializeField][Min(0)] private float minDivider;
    [SerializeField][Min(0)] private float maxDivider;
    [SerializeField][Min(0)] private float coroutineWaitDelay;

    [Header("Debug Settings")]
    [SerializeField] private bool drawOverlaps;
    [SerializeField] private bool drawDoors;
    
    [Header("Dungeon Prefabs")]
    [SerializeField] private GameObject wallPrefab;
    [SerializeField] private GameObject floorPrefab;

    private enum GenerationMode
    {
        instantanious,
        stepwise,
        manual
    }
    [SerializeField] private GenerationMode generationMode;

    private enum SearchAlgorithm
    {
        BFS,
        DFS
    }
    [SerializeField] private SearchAlgorithm searchAlgorithm;
    
    private RectInt minSizeBounds;
    private bool isCleared = true;
    private bool spacePressed;

    private List<RectInt> roomList = new();
    private List<RectInt> nextList = new();
    private List<RectInt> doneList = new();
    private List<RectInt> removeList  = new();
    private List<RectInt> wallList = new();
    private List<RectInt> doorList = new();
    private RectInt[] lastArray = new RectInt[2];

    private RectInt currentRoom;
    private RectInt otherCurrentRoom;

    private Graph<RectInt> graph = new();
    private NavMeshSurface navMeshSurface;
    
    private HashSet<Vector3> wallPositions = new HashSet<Vector3>();

    [Button(text: "Start Dungeon Mitosis", enabledMode: EButtonEnableMode.Playmode)]
    private void StartGenerationButton()
    {
        graph.Clear();
        GenerateDungeon();
    }
    
    [Button(text: "Bake NavMesh", enabledMode:EButtonEnableMode.Playmode)]
    private void BakeNavMesh()
    {
        navMeshSurface.BuildNavMesh();
    }

    [Button(text: "Clean The Slate", enabledMode: EButtonEnableMode.Playmode)]
    private void ClearButton()
    {
        Clear();
        graph.Clear();
    }

    private RectInt[] SplitRoom(RectInt roomToSplitP, bool splitDirectionP) //O(1)
    {
        RectInt[] newRooms = new RectInt[2]
        {
            new RectInt(roomToSplitP.position, roomToSplitP.size),
            new RectInt(roomToSplitP.position, roomToSplitP.size)
        };

        float divider = Random.Range(minDivider, maxDivider);

        if (splitDirectionP)
        {
            newRooms[0].width = Mathf.RoundToInt(newRooms[0].width / divider);
            newRooms[0].width = Mathf.Max(newRooms[0].width, minSize);
            newRooms[0].width = Mathf.Min(newRooms[0].width, roomToSplitP.width - minSize);
            newRooms[1].width -= newRooms[0].width;
            newRooms[1].x += newRooms[0].width;
        }
        else
        {
            newRooms[0].height = Mathf.RoundToInt(newRooms[0].height / divider);
            newRooms[0].height = Mathf.Max(newRooms[0].height, minSize);
            newRooms[0].height = Mathf.Min(newRooms[0].height, roomToSplitP.height - minSize);
            newRooms[1].height -= newRooms[0].height;
            newRooms[1].y += newRooms[0].height;
        }
        return newRooms;
    }

    private bool PlaceDoor(RectInt wallP, out RectInt doorOut) //O(1)
    {
        if (wallP.width * wallP.height > 3 * overlapSize * overlapSize)
        {
            RectInt door = wallP;
            if (wallP.width > wallP.height)
            {
                door.width = wallP.height;
                door.x += Random.Range(door.width * 3, wallP.width - door.width * 3) - door.width / 2;
            }
            else
            {
                door.height = wallP.width;
                door.y += Random.Range(door.height * 3, wallP.height - door.height * 3) - door.height / 2;
            }
            doorList.Add(door);
            for (int i = 0; i < door.width; i++)
            {
                for (int j = 0; j < door.height; j++)
                {
                    wallPositions.Add(new Vector3(door.x + i + 0.5f, 0, door.y + j + 0.5f));
                }
            }
            
            doorOut = door;
            return true;
        }
        else
        {
            doorOut = new();
            return false;
        }
    }
    
    private void BuildWall(Vector3 wall)
    {
        if (!wallPositions.Contains(wall))
        {
            Instantiate(wallPrefab, wall, Quaternion.identity, gameObject.transform);
            wallPositions.Add(wall);
        }
    }

    private IEnumerator Wait() //O(1)
    {
        switch (generationMode)
        {
            case GenerationMode.instantanious:
                break;
            case GenerationMode.stepwise:
                yield return new WaitForSeconds(coroutineWaitDelay);
                break;
            case GenerationMode.manual:
                yield return new WaitUntil(() => Input.GetKeyDown(KeyCode.Space));
                yield return null;
                break;
        }
    } 
    
    private IEnumerator PlaceWalls() //O(n^2)
    {
        roomList = doneList;
        doneList = new List<RectInt>();
        for (int i = 0; i < roomList.Count; i++)
        {
            RectInt room = roomList[i];
            currentRoom = room;

            RectInt biggerRoom = roomList[i];
            biggerRoom.size += new Vector2Int(overlapSize, overlapSize);

            for (int j = 0; j < roomList.Count; j++)
            {
                if (j != i)
                {
                    RectInt otherRoom = roomList[j];
                    otherCurrentRoom = otherRoom;

                    RectInt overlap = AlgorithmsUtils.Intersect(biggerRoom, otherRoom);

                    if (overlap.width > overlapSize || overlap.height > overlapSize)
                    {
                        if (overlap.height > overlap.width)
                        {
                            if (room.x < otherRoom.x)
                            {
                                overlap.x -= overlapSize / 2;
                            }
                            else
                            {
                                overlap.x += overlapSize / 2;
                            }
                        }
                        else if (overlap.width > overlap.height)
                        {
                            if (room.y < otherRoom.y)
                            {
                                overlap.y -= overlapSize / 2;
                            }
                            else if (room.y > otherRoom.y)
                            {
                                overlap.y += overlapSize / 2;
                            }
                        }
                        
                        wallList.Add(overlap);

                        if (generationMode != GenerationMode.instantanious)
                        {
                            yield return Wait();
                        }
                        
                        bool placedDoor = PlaceDoor(overlap, out RectInt doorOut);
                        if (placedDoor)
                        {
                            graph.AddEdge(doorOut, room);
                            graph.AddEdge(doorOut, otherRoom);
                        }
                        
                        if (generationMode != GenerationMode.instantanious)
                        {
                            yield return Wait();
                        }
                    }

                }

            }
            doneList.Add(room);
        }
        currentRoom = new();
        otherCurrentRoom = new();

    }

    private IEnumerator BuildDungeon()
    {
        foreach (var pos in wallPositions)
        {
            Instantiate(floorPrefab, pos, floorPrefab.transform.rotation, gameObject.transform);
        }
        
        foreach (var room in roomList)
        {
            int x = room.width;
            int y = room.height;

            for (int i = 1; i < x - 1; i++)
            {
                for (int j = 1; j < y - 1; j++)
                {
                    Instantiate(floorPrefab, new Vector3(room.x + i + 0.5f, 0, room.y + j + 0.5f), floorPrefab.transform.rotation, gameObject.transform);
                    
                    if (generationMode != GenerationMode.instantanious)
                    {
                        yield return Wait();
                    }
                }
                
            }
            
            for (int i = 0; i < x; i++)
            {
                Vector3 wallPos1 = new Vector3(room.x + i + 0.5f, 0, room.y + y - 0.5f);
                BuildWall(wallPos1);
                Vector3 wallPos2 = new Vector3(room.x + i + 0.5f, 0, room.y + 0.5f);
                BuildWall(wallPos2);
                
                if (generationMode != GenerationMode.instantanious)
                {
                    yield return Wait();
                }

            }

            for (int i = 1; i < y - 1; i++)
            {
                Vector3 wallpos3 = new Vector3(room.x + 0.5f, 0, room.y + i + 0.5f);
                BuildWall(wallpos3);
                Vector3 wallPos4 = new Vector3(room.x + x - 0.5f, 0, room.y + i + 0.5f);
                BuildWall(wallPos4);

                if (generationMode != GenerationMode.instantanious)
                {
                    yield return Wait();
                }

            }

        }
        
    }
    
    private IEnumerator GeneratorCoroutine() //O(n^2)
    {
        isCleared = false;
        while (roomList.Count != 0)
        {
            foreach (RectInt room in roomList)
            {
                currentRoom = room;

                if (generationMode != GenerationMode.instantanious)
                {
                    yield return Wait();
                }

                bool splitDirection;
                if (room.width / 2 < minSize && room.height / 2 < minSize)
                {
                    doneList.Add(room);
                }
                else
                {
                    if (room.width / 2 < minSize)
                    {
                        splitDirection = false;
                    }
                    else if (room.height / 2 < minSize)
                    {
                        splitDirection = true;
                    }
                    else
                    {
                        splitDirection = Random.Range(0, 2) == 1;
                    }

                    RectInt[] newRooms = SplitRoom(room, splitDirection);
                    lastArray[0] = newRooms[0];
                    lastArray[1] = newRooms[1];

                    if (generationMode != GenerationMode.instantanious)
                    {
                        yield return Wait();
                    }

                    nextList.Add(newRooms[0]);
                    nextList.Add(newRooms[1]);
                }

                if (generationMode != GenerationMode.instantanious)
                {
                    yield return Wait();
                }
            }
            roomList = nextList;
            nextList = new List<RectInt>();
        }
        lastArray = new RectInt[2];
        currentRoom = new();

        yield return StartCoroutine(PlaceWalls());
        
        if (generationMode != GenerationMode.instantanious)
        {
            yield return Wait();
        }

        bool isConnected = false;
        switch (searchAlgorithm)
        {
            case SearchAlgorithm.BFS:
                isConnected = graph.CheckConnectivityBFS();
                break;
            case SearchAlgorithm.DFS:
                isConnected = graph.CheckConnectivityDFS();
                break;
        }
        if (isConnected)
        {
            print("Graph is fully connected");
        }
        else
        {
            print("Graph is not fully connected");
        }
        
        yield return StartCoroutine(BuildDungeon());
        BakeNavMesh();
        Debug.Log(doorList.Count);
        Debug.Log(roomList.Count + doorList.Count);
        Debug.Log(graph.GetNodeCount());
        
    }
    private void GenerateDungeon()
    {
        Clear();
        roomList.Add(new RectInt(roomBounds.position, roomBounds.size));
        StartCoroutine(GeneratorCoroutine());
    }

    private void Clear()
    {
        StopAllCoroutines();
        roomList = new();
        nextList = new();
        doneList = new();
        removeList = new();
        wallList = new();
        doorList = new();
        lastArray = new RectInt[2];
        isCleared = true;
        currentRoom = new();
        otherCurrentRoom = new();
        wallPositions = new();

        foreach (Transform child in transform)
        {
            Destroy(child.gameObject);
        }
    }

    private void DrawDebug()
    {
        foreach (var room in roomList)
        {
            AlgorithmsUtils.DebugRectInt(room, Color.white);
        }
        foreach (var room in nextList)
        {
            AlgorithmsUtils.DebugRectInt(room, Color.black);
        }
        foreach (var room in doneList)
        {
            AlgorithmsUtils.DebugRectInt(room, Color.green);
        }
        foreach (var room in removeList)
        {
            AlgorithmsUtils.DebugRectInt(room, Color.red);
        }

        if (drawOverlaps)
        {
            foreach (var wall in wallList)
            {
                AlgorithmsUtils.DebugRectInt(wall, Color.blue);
            }
        }
        if (drawDoors)
        {
            foreach (var door in doorList)
            {
                AlgorithmsUtils.DebugRectInt(door, Color.cyan);
            }
        }

        foreach (var node in graph.GetNodes())
        {
            foreach (var edge in graph.GetNeighbors(node))
            {
                Debug.DrawLine(new Vector3(node.center.x, 0, node.center.y), new Vector3(edge.center.x, 0, edge.center.y), Color.white);
            }
        }
        AlgorithmsUtils.DebugRectInt(currentRoom, Color.yellow);
        AlgorithmsUtils.DebugRectInt(otherCurrentRoom, Color.magenta);
        AlgorithmsUtils.DebugRectInt(lastArray[0], Color.cyan);
        AlgorithmsUtils.DebugRectInt(lastArray[1], Color.cyan);
    }
    
    private void Start()
    {
        navMeshSurface = FindObjectOfType<NavMeshSurface>();
    }
    private void Update()
    {
        if (isCleared)
        {
            minSizeBounds = new RectInt(roomBounds.position, new Vector2Int(minSize, minSize));

            AlgorithmsUtils.DebugRectInt(roomBounds, Color.yellow);
            AlgorithmsUtils.DebugRectInt(minSizeBounds, Color.yellow);
        }

        DrawDebug();
        
    }


    public RectInt GetDungeonBounds()
    {
        return roomBounds;
    }

    public List<RectInt> GetDungeonRooms()
    {
        return roomList;
    }
    
    public List<RectInt> GetDungeonDoors()
    {
        return doorList;
    }
}
