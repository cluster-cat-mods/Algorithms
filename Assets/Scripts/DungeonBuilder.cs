using System;
using UnityEngine;
using NaughtyAttributes;
using Unity.AI.Navigation;

public class DungeonBuilder : MonoBehaviour
{
    [SerializeField] private GameObject[] prefabs = new GameObject[16];
    
    private TileMapGenerator _tileMapGenerator;
    private int[,] _tileMap;
    private DungeonGenerator _dungeonGenerator;
    private NavMeshSurface _navMeshSurface;


    private void Start()
    {
        _tileMapGenerator = GetComponent<TileMapGenerator>();
        _dungeonGenerator = GetComponent<DungeonGenerator>();
        _navMeshSurface = FindObjectOfType<NavMeshSurface>();
    }

    private void BuildTile(int row,  int col)
    {
        int val = _tileMap[row, col] | _tileMap[row, col + 1] << 1 | _tileMap[row + 1, col + 1] << 2 | _tileMap[row + 1, col] << 3;
        Instantiate(prefabs[val], new Vector3(col, 0, row), Quaternion.identity, transform);
    }

    [Button]
    private void BuildDungeon()
    {
        _tileMap = _tileMapGenerator.GetTileMap();
        
        foreach (var room in _dungeonGenerator.GetDungeonRooms())
        {
            for (int r = 0; r < room.height - 1; r++)
            {
                for (int c = 0; c < room.width - 1; c++)
                {
                    BuildTile(room.position.y + r, room.position.x + c);
                }
            }
        }

        foreach (var door in _dungeonGenerator.GetDungeonDoors())
        {
            for (int r = -1; r < door.height; r++)
            {
                for (int c = -1; c < door.width; c++)
                {
                    BuildTile(door.position.y + r, door.position.x + c);
                }
            }
        }
        
        _navMeshSurface.BuildNavMesh();

    }


}
