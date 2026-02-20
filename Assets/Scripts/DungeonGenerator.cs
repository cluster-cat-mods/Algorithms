using NaughtyAttributes;
using Unity.VisualScripting;
using UnityEngine;
using System.Collections.Generic;
using System.Collections;
using Unity.PlasticSCM.Editor.WebApi;
using System.Linq;

public class DungeonGenerator : MonoBehaviour
{
    [Header("Generation Settings")]
    [SerializeField] private RectInt roomBounds = new RectInt(0, 0, 100, 50);
    [SerializeField] private int overlapSize;
    [SerializeField] private int minSize;
    [SerializeField] private float minDivider;
    [SerializeField] private float maxDivider;

    private RectInt outerRoomBounds;
    private bool isGenerating = false;

    private List<RectInt> roomList = new List<RectInt>();
    private List<RectInt> nextList = new List<RectInt>();
    private List<RectInt> doneList = new List<RectInt>();
    private List<RectInt> wallList = new List<RectInt>();


    [Button(text: "Start Dungeon Mitosis", enabledMode: EButtonEnableMode.Playmode)]
    private void StartGenerationButton()
    {
        GenerateDungeon();
    }


    private RectInt[] SplitRoom(RectInt roomToSplitP)
    {
        RectInt[] newRooms = new RectInt[2]
        {
            new RectInt(roomToSplitP.position, roomToSplitP.size),
            new RectInt(roomToSplitP.position, roomToSplitP.size)
        };  
        RectInt[] overlaps = new RectInt[2];


        float divider = Random.Range(minDivider, maxDivider);
        if (Random.Range(0, 2) == 1)
        {
            newRooms[0].width = Mathf.RoundToInt(newRooms[0].width / divider);
            newRooms[1].width -= newRooms[0].width;
            newRooms[1].x += newRooms[0].width;
            
            overlaps[0] = newRooms[0];
            overlaps[0].width += overlapSize;
            overlaps[1] = newRooms[1];
            overlaps[1].width += overlapSize;
            overlaps[1].x -= overlapSize;

        }
        else
        {
            newRooms[0].height = Mathf.RoundToInt(newRooms[0].height / divider);
            newRooms[1].height -= newRooms[0].height;
            newRooms[1].y += newRooms[0].height;

            overlaps[0] = newRooms[0];
            overlaps[0].height += overlapSize;
            overlaps[1] = newRooms[1];
            overlaps[1].height += overlapSize;
            overlaps[1].y -= overlapSize;
        }

        wallList.Add(AlgorithmsUtils.Intersect(overlaps[0], overlaps[1]));

        return newRooms;
    }

    IEnumerator GeneratorCoroutine()
    {
        while (roomList.Count != 0)
        {
            foreach (RectInt room in roomList)
            {
                if (!doneList.Contains(room) && room.width > minSize && room.height > minSize)
                {
                    RectInt[] newRooms = SplitRoom(room);
                    foreach (RectInt newRoom in newRooms)
                    {
                        nextList.Add(newRoom);
                    }
                }
                else
                {
                    doneList.Add(room);
                }
                yield return new WaitForSeconds(0.1f);
            }
            roomList = nextList;
            nextList = new List<RectInt>();
        }
    }
    private void GenerateDungeon()
    {
        isGenerating = true;

        roomList = new List<RectInt>();
        nextList = new List<RectInt>();
        doneList = new List<RectInt>();
        wallList = new List<RectInt>();
        roomList.Add(new RectInt(roomBounds.position, roomBounds.size));

        StartCoroutine(GeneratorCoroutine());

        isGenerating = false;
    }


    void Update()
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
        foreach (var wall in wallList)
        {
            AlgorithmsUtils.DebugRectInt(wall, Color.blue);
        }
        
        if (!isGenerating)
        {
            outerRoomBounds = roomBounds;
            outerRoomBounds.width += 2 * overlapSize;
            outerRoomBounds.height += 2 * overlapSize;
            outerRoomBounds.x -= overlapSize;
            outerRoomBounds.y -= overlapSize;
        }

        AlgorithmsUtils.DebugRectInt(roomBounds, Color.yellow);
        AlgorithmsUtils.DebugRectInt(outerRoomBounds, Color.yellow);
    }

}
