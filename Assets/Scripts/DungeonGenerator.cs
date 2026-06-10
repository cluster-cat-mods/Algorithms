using System;
using NaughtyAttributes;
using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using Unity.AI.Navigation;
using UnityEngine.AI;
using Random = UnityEngine.Random;

public class DungeonGenerator : MonoBehaviour
{
    [Foldout("Generation Settings"), SerializeField] private RectInt roomBounds = new RectInt(0, 0, 100, 50);
    [Foldout("Generation Settings"), SerializeField, Min(0)] private int minSize;
    [Foldout("Generation Settings"), SerializeField, Min(2)] private float divisionRange;
    [Foldout("Generation Settings"), SerializeField, Min(0)] private int removeCount; 
    [Foldout("Generation Settings"), SerializeField, Min(0)] private float coroutineWaitDelay;
    private enum SearchAlgorithm
    {
        BFS,
        DFS,
        DFSRecursive
    }
    [Foldout("Generation Settings"), SerializeField] private SearchAlgorithm searchAlgorithm;
    [Space]
    [Foldout("Generation Settings"), SerializeField] private int seed;
    [Foldout("Generation Settings"), SerializeField] private bool useRandomSeed;
    
    private enum GenerationMode
    {
        instantanious,
        stepwise,
        manual
    }
    [Foldout("Debug Settings"), SerializeField] private GenerationMode generationMode;
    [Foldout("Debug Settings"), SerializeField] private bool drawBounds;
    [Foldout("Debug Settings"), SerializeField, ShowIf("drawBounds")] private Color boundsColor = Color.yellow;
    [Foldout("Debug Settings"), SerializeField] private bool drawRooms;
    [Foldout("Debug Settings"), SerializeField, ShowIf("drawRooms")] private Color roomColor = Color.white;
    [Foldout("Debug Settings"), SerializeField, ShowIf("drawRooms")] private Color nextColor = Color.gray;
    [Foldout("Debug Settings"), SerializeField, ShowIf("drawRooms")] private Color doneColor = Color.green;
    [Foldout("Debug Settings"), SerializeField, ShowIf("drawRooms")] private Color selectedColor = Color.yellow;
    [Foldout("Debug Settings"), SerializeField, ShowIf("drawRooms")] private Color otherSelectedColor = Color.magenta;
    
    [Foldout("Debug Settings"), SerializeField] private bool drawWalls;
    [Foldout("Debug Settings"), SerializeField, ShowIf("drawWalls")] private Color wallColor = Color.blue;
    [Foldout("Debug Settings"), SerializeField] private bool drawDoors;
    [Foldout("Debug Settings"), SerializeField, ShowIf("drawDoors")] private Color doorColor = Color.cyan;
    [Foldout("Debug Settings"), SerializeField] private bool drawGraph;
    [Foldout("Debug Settings"), SerializeField, ShowIf("drawGraph")] private Color graphColor = Color.white;
    
    
    private bool _isCleared = true;
    private bool _spacePressed;

    private RectInt _minSizeBounds;
        
    private List<RectInt> _roomList = new();
    private List<RectInt> _nextList = new();
    private List<RectInt> _doneList = new();
    private List<RectInt> _wallList = new();
    private List<RectInt> _doorList = new();
    private RectInt[] _lastArray = new RectInt[2];
    
    private RectInt _currentRoom;
    private RectInt _otherCurrentRoom;

    private Graph<RectInt> _graph = new();

    private RectInt[] SplitRoom(RectInt roomToSplitP) //O(1)
    {
        bool splitDirection;
        if (roomToSplitP.width / 2 < minSize || roomToSplitP.height / 2 < minSize)
        {
            splitDirection = !(roomToSplitP.width / 2 < minSize);
        }
        else
        {
            splitDirection = Random.Range(0, 2) == 1;
        }
        
        RectInt[] newRooms = new RectInt[2]
        {
            new (roomToSplitP.position, roomToSplitP.size),
            new (roomToSplitP.position, roomToSplitP.size)
        };

        float divider = Random.Range(2, divisionRange);

        if (splitDirection)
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
        if (wallP.width * wallP.height > 12)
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
            _doorList.Add(door);
            
            doorOut = door;
            return true;
        }

        doorOut = new();
        return false;
    }

    private List<RectInt> SortList(List<RectInt> listP) //O(n*(n-1)) -> O(n^2)
    {
        bool sorted =  false;
        while (!sorted)
        {
            sorted = true;
            for (int i = 0; i < listP.Count - 1; i++)
            {
                if (listP[i].width * listP[i].height > listP[i + 1].width * listP[i + 1].height)
                {
                    (listP[i], listP[i + 1]) = (listP[i + 1], listP[i]);
                    sorted = false;
                }
            }
        }
        return listP;
    }

    private void SetSeed() //O(1)
    {
        if (useRandomSeed)
        {
            seed = DateTime.Now.GetHashCode();
            Debug.Log("Seed: " + seed);
        }
        else
        {
            Debug.Log("Seed: " + seed + " (Random)");
        }

        Random.InitState(seed);
    }
    

    public IEnumerator Wait() //O(1)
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

    private IEnumerator GenerateRooms()
    {
        while (_roomList.Count != 0)
        {
            foreach (RectInt room in _roomList)
            {
                _currentRoom = room;

                if (generationMode != GenerationMode.instantanious)
                {
                    yield return Wait();
                }
                
                if (room.width / 2 < minSize && room.height / 2 < minSize)
                {
                    _doneList.Add(room);
                }
                else
                {
                    _lastArray = SplitRoom(room);

                    if (generationMode != GenerationMode.instantanious)
                    {
                        yield return Wait();
                    }

                    _nextList.Add(_lastArray[0]);
                    _nextList.Add(_lastArray[1]);
                }

                if (generationMode != GenerationMode.instantanious)
                {
                    yield return Wait();
                }
            }
            _roomList = _nextList;
            _nextList = new();
        }
        _lastArray = new RectInt[2];
        _currentRoom = new();
        
        Debug.Log("Generated " + _doneList.Count + " rooms");
    }
    
    private IEnumerator GenerateWalls() //O((n*(n+1))/2) -> O(n^2)
    {
        _roomList = _doneList;
        _doneList = new();
        for (int i = 0; i < _roomList.Count; i++)
        {
            RectInt room = _roomList[i];
            _currentRoom = room;

            RectInt biggerRoom = _roomList[i];
            biggerRoom.size += new Vector2Int(4, 4);
            biggerRoom.position += new Vector2Int(-2, -2);
            
            for (int j = 0; j < _roomList.Count; j++)
            {
                if (j == i) continue;
                
                RectInt otherRoom = _roomList[j];
                _otherCurrentRoom = otherRoom;

                RectInt overlap = AlgorithmsUtils.Intersect(biggerRoom, otherRoom);

                if (overlap.width <= 2 && overlap.height <= 2) continue;

                if (overlap.position.x != room.position.x)
                {
                    overlap.x += overlap.position.x > room.position.x ? -1 : 1;
                }       
                if (overlap.position.y != room.position.y)
                {
                    overlap.y += overlap.position.y > room.position.y ? -1 : 1;
                }        
                _wallList.Add(overlap);

                if (generationMode != GenerationMode.instantanious)
                {
                    yield return Wait();
                }
                
                if (PlaceDoor(overlap, out RectInt doorOut))
                {
                    _graph.AddEdge(doorOut, room);
                    _graph.AddEdge(doorOut, otherRoom);
                }
                        
                if (generationMode != GenerationMode.instantanious)
                {
                    yield return Wait();
                }
                
            }

            if (_graph.GetNodes().Contains(room))
            {
                _doneList.Add(room);
                
            }
            _roomList.Remove(room);
            i--;

        }
        _currentRoom = new();
        _otherCurrentRoom = new();

        Debug.Log("Generated " + _wallList.Count + " walls and " + _doorList.Count + " doors");
    }
    
    private IEnumerator RemoveRooms() //O(n)
    {
        _roomList = SortList(_doneList);
        _doneList = new ();

        int roomCount = _roomList.Count;
        for (int i = roomCount - 1; i > roomCount - 1 - removeCount; i--)
        {
            _otherCurrentRoom = _roomList[i];
            
            if (generationMode != GenerationMode.instantanious)
            {
                yield return Wait();
            }
            
            _roomList.Remove(_roomList[i]);
        }
        _doneList = _roomList;

        Debug.Log("Removed " + removeCount + " rooms");
    }

    private IEnumerator FixConnectivity() //O(n)
    {
        _roomList = _doneList;
        _doneList = new();


        HashSet<RectInt> visited = new();
        switch (searchAlgorithm)
        {
            case SearchAlgorithm.BFS:
                _graph.CheckConnectivityBFS(out visited);
                break;
            case SearchAlgorithm.DFS:
                _graph.CheckConnectivityDFS(out  visited);
                break;
            case SearchAlgorithm.DFSRecursive:
                _graph.CheckConnectivityDFSRecursive(out visited);
                break;
        }

        foreach (RectInt room in _roomList)
        {
            if (visited.Contains(room))
            {
                _doneList.Add(room);
            }
            else
            {
                _graph.RemoveNode(room);
            }
            
            if (generationMode != GenerationMode.instantanious)
            {
                yield return Wait();
            }
            
        }
        _roomList = _doneList;
        _doneList = new ();
        
        for (int i = 0; i < _doorList.Count; i++)
        {
            if (!visited.Contains(_doorList[i]))
            {
                _graph.RemoveNode(_doorList[i]);
                _doorList.Remove(_doorList[i]);
                i--;
            }
            
            if (generationMode != GenerationMode.instantanious)
            {
                yield return Wait();
            }
            
        }
        for (int i = 0; i < _wallList.Count; i++)
        {
            bool hasOverlap = false;
            for (int j = 0; j < _roomList.Count; j++)
            {
                RectInt overlap = AlgorithmsUtils.Intersect(_wallList[i], _roomList[j]);
                if (overlap is { width: <= 0, height: <= 0 }) continue;
                
                hasOverlap = true;
                break;

            }

            if (!hasOverlap)
            {
                _wallList.Remove(_wallList[i]);
                i--;
            }
            
            if (generationMode != GenerationMode.instantanious)
            {
                yield return Wait();
            }
            
        }
        
        Debug.Log("Removed unconnected rooms including their walls and doors");
    }
    
    private void CheckConnectivity()
    {
        bool isConnected = false;
        HashSet<RectInt> visited = new();
        switch (searchAlgorithm)
        {
            case SearchAlgorithm.BFS:
                isConnected = _graph.CheckConnectivityBFS(out visited);
                break;
            case SearchAlgorithm.DFS:
                isConnected = _graph.CheckConnectivityDFS(out  visited);
                break;
            case SearchAlgorithm.DFSRecursive:
                isConnected = _graph.CheckConnectivityDFSRecursive(out visited);
                break;
        }

        string debugMsg = isConnected ? "Graph is fully connected" : "Graph is not fully connected";
        Debug.Log(debugMsg + " with " + visited.Count + " nodes in the graph, " + _roomList.Count + " of which are rooms and " + _doorList.Count + " of which are doors");
    }
    
    private IEnumerator GeneratorCoroutine() //O(n^2)
    {
        SetSeed();
        yield return StartCoroutine(GenerateRooms());
        yield return StartCoroutine(RemoveRooms());
        yield return StartCoroutine(GenerateWalls());
        yield return StartCoroutine(FixConnectivity());
        CheckConnectivity();
        
        
    }
    
    [Button]
    private void GenerateDungeon()
    {
        Clear();
        _roomList.Add(new RectInt(roomBounds.position, roomBounds.size));
        _isCleared = false;
        StartCoroutine(GeneratorCoroutine());
    }
    

    [Button]
    private void Clear()
    {
        StopAllCoroutines();
        _roomList.Clear();
        _nextList.Clear();
        _doneList .Clear();
        _wallList.Clear();
        _doorList.Clear();
        _lastArray = new RectInt[2];
        _isCleared = true;
        _currentRoom = new();
        _otherCurrentRoom = new();

        _graph.Clear();
        
        foreach (Transform child in transform)
        {
            Destroy(child.gameObject);
        }
    }

    private void DrawDebug()
    {
        if (_isCleared && drawBounds)
        {
            AlgorithmsUtils.DebugRectInt(roomBounds, boundsColor);

            _minSizeBounds = new RectInt(roomBounds.position, new Vector2Int(minSize, minSize));
            AlgorithmsUtils.DebugRectInt(_minSizeBounds, boundsColor);
        }
        
        if (drawRooms) 
        {
            foreach (var room in _roomList) AlgorithmsUtils.DebugRectInt(room, roomColor);
            foreach (var room in _nextList) AlgorithmsUtils.DebugRectInt(room, nextColor);
            foreach (var room in _doneList) AlgorithmsUtils.DebugRectInt(room, doneColor);
            AlgorithmsUtils.DebugRectInt(_currentRoom, selectedColor);
            AlgorithmsUtils.DebugRectInt(_otherCurrentRoom, otherSelectedColor);
            foreach (var room in _lastArray) AlgorithmsUtils.DebugRectInt(room, otherSelectedColor);
        }
        if (drawWalls) foreach (var wall in _wallList)
        {
            AlgorithmsUtils.DebugRectInt(wall, wallColor);
        }
        if (drawDoors) foreach (var door in _doorList)
        {
            AlgorithmsUtils.DebugRectInt(door, doorColor);
        }
        if (drawGraph)
        {
            foreach (var node in _graph.GetNodes())
            {
                foreach (var edge in _graph.GetNeighbors(node))
                {
                    Debug.DrawLine(new Vector3(node.center.x, 0, node.center.y), new Vector3(edge.center.x, 0, edge.center.y), graphColor);
                }
            }
        }
        
        
    }
    
    private void Update()
    {
        DrawDebug();
    }


    public RectInt GetDungeonBounds()
    {
        return roomBounds;
    }
    public List<RectInt> GetDungeonRooms()
    {
        return _roomList;
    }
    public List<RectInt> GetDungeonWalls()
    {
        return _wallList;
    }
    public List<RectInt> GetDungeonDoors()
    {
        return _doorList;
    }

    public Graph<RectInt> GetDungeonGraph()
    {
        return _graph;
    }
}
