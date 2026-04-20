using UnityEngine;
using NaughtyAttributes;

public class TileMapGenerator : MonoBehaviour
{
    private DungeonGenerator _dungeonGenerator;
    private int[,] _tileMap;
    [SerializeField] private bool drawTileMap = false;
    
    private void Start()
    {
        _dungeonGenerator = GetComponent<DungeonGenerator>();
    }
    
    [Button]
    public void GenerateTileMap()
    {
        if (_dungeonGenerator == null)
        {
            _dungeonGenerator = GetComponent<DungeonGenerator>();
        }
        int[,] tileMap = new int[_dungeonGenerator.GetDungeonBounds().height, _dungeonGenerator.GetDungeonBounds().width];
        
        for (int r = 0; r < tileMap.GetLength(0); r++)
        {
            for (int c = 0; c < tileMap.GetLength(1); c++)
            {
                tileMap[r, c] = 0;
            }
        }
        
        foreach (var room in _dungeonGenerator.GetDungeonRooms())
        {
            AlgorithmsUtils.FillRectangleOutline(tileMap, room, 1);
        }

        foreach (var door in _dungeonGenerator.GetDungeonDoors())
        {
            AlgorithmsUtils.FillRectangleOutline(tileMap, door, 0);
        }   
        
        _tileMap = tileMap;
    }
    
    public int[,] GetTileMap()
    {
        return _tileMap;
    }
    
    private void OnDrawGizmos()
    {
        if (_tileMap == null || !drawTileMap) return;
        for (int r = 0; r < _tileMap.GetLength(0); r++)
        {
            for (int c = 0; c < _tileMap.GetLength(1); c++)
            {
                if (_tileMap[r, c] == 1)
                {
                    Gizmos.color = Color.red;
                }
                else
                {
                    Gizmos.color = Color.green;
                }
                Gizmos.DrawCube(new Vector3(c,-1,r), new Vector3(0.8f,0.8f,0.8f));
            }
        }
    }
    
}
