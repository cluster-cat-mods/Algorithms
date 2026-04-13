using UnityEngine;
using NaughtyAttributes;
using System.Text;
using System.Collections.Generic;

public class TileMapGenerator : MonoBehaviour
{
    private DungeonGenerator _dungeonGenerator;
    private int [,] _tileMap;
    
    private void Start()
    {
        _dungeonGenerator = GetComponent<DungeonGenerator>();
    }
    
    [Button]
    public void GenerateTileMap()
    {
        if (_tileMap == null)
        {
            _dungeonGenerator = GetComponent<DungeonGenerator>();
        }
        int [,] tileMap = new int[_dungeonGenerator.GetDungeonBounds().height, _dungeonGenerator.GetDungeonBounds().width];
        int rows = tileMap.GetLength(0);
        int cols = tileMap.GetLength(1);
		
        //Fill the map with empty spaces
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                tileMap[r, c] = 0;
            }
        }
        
        
        //Draw the rooms
        foreach (var room in _dungeonGenerator.GetDungeonRooms())
        {
            AlgorithmsUtils.FillRectangleOutline(tileMap, room, 1);
        }
        //Draw the doors
        foreach (var door in _dungeonGenerator.GetDungeonDoors())
        {
            AlgorithmsUtils.FillRectangleOutline(tileMap, door, 1);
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
        return _tileMap.Clone() as int[,];
    }
    
    [Button]
    public void PrintTileMap()
    {
        Debug.Log(ToString(true));
    }
    
    
}
