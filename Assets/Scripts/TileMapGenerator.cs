using UnityEngine;
using NaughtyAttributes;
using System.Text;
using System.Collections.Generic;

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
    
    public string ToString(bool flip)
    {
        if (_tileMap == null) return "Tile map not generated yet.";
        
        int rows = _tileMap.GetLength(0);
        int cols = _tileMap.GetLength(1);
        
        var sb = new StringBuilder();
    
        int start = flip ? rows - 1 : 0;
        int end = flip ? -1 : rows;
        int step = flip ? -1 : 1;

        for (int i = start; i != end; i += step)
        {
            for (int j = 0; j < cols; j++)
            {
                sb.Append((_tileMap[i, j]==0?'0':'#')); //Replaces 1 with '#' making it easier to visualize
            }
            sb.AppendLine();
        }
    
        return sb.ToString();
    }
    
    public int[,] GetTileMap()
    {
        return _tileMap;
    }
    
    [Button]
    public void PrintTileMap()
    {
        Debug.Log(ToString(true));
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
                Gizmos.DrawCube(new Vector3(c,0,r), new Vector3(0.8f,0.8f,0.8f));
            }
        }
    }
    
}
