using NaughtyAttributes;
using UnityEngine;
using System.Collections.Generic;
using System.Collections;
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
    [SerializeField][Min(0)] private int purgeCount;

    [Header("Debug Settings")]
    [SerializeField] private bool drawOverlaps;
    [SerializeField] private bool drawDoors;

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

    private RectInt outerRoomBounds;
    private RectInt minSizeBounds;
    private bool isCleared = true;
    private bool spacePressed;

    private List<RectInt> roomList = new();
    private List<RectInt> nextList = new();
    private List<RectInt> doneList = new();
    private List<RectInt> removeList  = new();
    private List<RectInt> wallList = new();
    private List<RectInt> DoorList = new();
    private RectInt[] lastArray = new RectInt[2];

    private RectInt currentRoom;
    private RectInt otherCurrentRoom;

    private Graph<RectInt> graph = new();

    [Button(text: "Start Dungeon Mitosis", enabledMode: EButtonEnableMode.Playmode)]
    private void StartGenerationButton()
    {
        graph.Clear();
        GenerateDungeon();
    }

    [Button(text: "Clean The Slate", enabledMode: EButtonEnableMode.Playmode)]
    private void ClearButton()
    {
        Clear();
        graph.Clear();
    }


    private RectInt[] SplitRoom(RectInt roomToSplitP, bool splitDirectionP)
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

    private bool PlaceDoor(RectInt wallP, out RectInt doorOut)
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
            DoorList.Add(door);
            doorOut = door;
            return true;
        }
        else
        {
            doorOut = new();
            return false;
        }
    }
    
    public void BreakCyclesBFS(RectInt startNode)
    {
        Queue<RectInt> queue = new Queue<RectInt>();
        HashSet<RectInt> visited = new HashSet<RectInt>();
        queue.Enqueue(startNode);
        visited.Add(startNode);
        while (queue.Count > 0)
        {
            RectInt v = queue.Dequeue();
            
            foreach (var edge in graph.GetNeighbors(v))
            {
                if (!visited.Contains(edge))
                {
                    queue.Enqueue(edge);
                    visited.Add(edge);
                }
                else if (edge.size == new Vector2Int(overlapSize, overlapSize))
                {
                    RectInt[] neighbours = new RectInt[2];
                    neighbours[0] = graph.GetNeighbors(edge)[0];
                    neighbours[1] = graph.GetNeighbors(edge)[1];
                    
                    graph.RemoveNode(edge);

                    if (!graph.CheckConnectivity())
                    {
                        graph.AddEdge(edge,  neighbours[0]);
                        graph.AddEdge(edge,  neighbours[1]);
                    }
                }
            }
            
        }
        
        
    }

    private IEnumerator Wait()
    {
        if (generationMode == GenerationMode.stepwise)
        {
            yield return new WaitForSeconds(coroutineWaitDelay);
        }
        else if (generationMode == GenerationMode.manual)
        {
            yield return new WaitUntil(() => Input.GetKeyDown(KeyCode.Space));
            yield return null;
        }
    }
    
    private IEnumerator PlaceWalls()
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
    
    private IEnumerator GeneratorCoroutine()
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

        BreakCyclesBFS(graph.GetNodes()[0]);
        
        if (generationMode != GenerationMode.instantanious)
        {
            yield return Wait();
        }
        
        if (graph.CheckConnectivity())
        {
            print("Graph fully connected");
        }
        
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
        DoorList = new();
        lastArray = new RectInt[2];
        isCleared = true;
        currentRoom = new();
        otherCurrentRoom = new();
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
            foreach (var door in DoorList)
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
    
    void Update()
    {
        if (isCleared)
        {
            outerRoomBounds = roomBounds;
            outerRoomBounds.size += new Vector2Int(overlapSize, overlapSize) * 2;
            outerRoomBounds.position -= new Vector2Int(overlapSize, overlapSize);

            minSizeBounds = new RectInt(roomBounds.position, new Vector2Int(minSize, minSize));

            AlgorithmsUtils.DebugRectInt(roomBounds, Color.yellow);
            AlgorithmsUtils.DebugRectInt(minSizeBounds, Color.yellow);
        }

        DrawDebug();
        AlgorithmsUtils.DebugRectInt(outerRoomBounds, Color.yellow);
        
    }

}
