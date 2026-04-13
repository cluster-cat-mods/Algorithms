using UnityEngine;
using NaughtyAttributes;

public class DungeonBuilder : MonoBehaviour
{
    [SerializeField] private GameObject[] prefabs = new GameObject[16];
    private TileMapGenerator _tileMapGenerator;
    private DungeonGenerator _dungeonGenerator;
    private int[,] _tileMap;

    private void Start()
    {
        _tileMapGenerator = GetComponent<TileMapGenerator>();
        _dungeonGenerator = GetComponent<DungeonGenerator>();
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
        
        /*
        for (int r = 0; r < _tileMap.GetLength(0) ; r++)
        {
            for (int c = 0; c < _tileMap.GetLength(1); c++)
            {
                if (_tileMap[r, c] == 1)
                {
                    Instantiate(prefabs[0], new Vector3(c, 0, r), Quaternion.identity, transform);
                }
            }
        }
        */

    }
}
