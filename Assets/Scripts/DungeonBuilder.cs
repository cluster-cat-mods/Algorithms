using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using NaughtyAttributes;
using Unity.AI.Navigation;

public class DungeonBuilder : MonoBehaviour
{
    [SerializeField] private GameObject[] prefabs = new GameObject[16];
    private enum GenerationMode
    {
        instantanious,
        stepwise,
        manual
    }
    [SerializeField] private GenerationMode generationMode;
    
    private TileMapGenerator _tileMapGenerator;
    private int[,] _tileMap;
    private DungeonGenerator _dungeonGenerator;
    
    private NavMeshSurface _navMeshSurface;

    private void Start()
    {
        _tileMapGenerator = GetComponent<TileMapGenerator>();
        _dungeonGenerator = GetComponent<DungeonGenerator>();
        _navMeshSurface = GetComponent<NavMeshSurface>();
    }

    private void BuildTile(int row,  int col)
    {
        int val = _tileMap[row, col] | _tileMap[row, col + 1] << 1 | _tileMap[row + 1, col + 1] << 2 | _tileMap[row + 1, col] << 3;
        Instantiate(prefabs[val], new Vector3(col, 0, row), Quaternion.identity, transform);
    }
    
    private IEnumerator FillRoom(RectInt roomP)
    {
        for (int r = 0; r < roomP.height - 1; r++)
        {
            for (int c = 0; c < roomP.width - 1; c++)
            {
                BuildTile(roomP.position.y + r, roomP.position.x + c);

                if (generationMode != GenerationMode.instantanious)
                {
                    yield return _dungeonGenerator.Wait();
                }
            }
        }
        
    }

    private IEnumerator FillDoor(RectInt doorP)
    {
        for (int r = -1; r < doorP.height; r++)
        {
            for (int c = -1; c < doorP.width; c++)
            {
                BuildTile(doorP.position.y + r, doorP.position.x + c);
                
                if (generationMode != GenerationMode.instantanious)
                {
                    yield return _dungeonGenerator.Wait();
                }
            }
        }
        
    }

    [Button]
    private void BuildDungeon()
    {
        _tileMap = _tileMapGenerator.GetTileMap();
        
        foreach (var room in _dungeonGenerator.GetDungeonRooms())
        {
            StartCoroutine(FillRoom(room));
        }

        foreach (var door in _dungeonGenerator.GetDungeonDoors())
        {
            StartCoroutine(FillDoor(door));
        }

        Debug.Log("Dungeon fully build");
    }
    
    [Button]
    private void BuildNavMesh()
    {
        _navMeshSurface.BuildNavMesh();
        
        Debug.Log("Generated NavMesh");
    }

    
}
