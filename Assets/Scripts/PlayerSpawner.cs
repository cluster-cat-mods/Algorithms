using UnityEngine;
using NaughtyAttributes;

public class PlayerSpawner : MonoBehaviour
{
    [SerializeField] private GameObject player;
    
    private DungeonGenerator _dungeonGenerator;
    private Graph<RectInt> _graph;
    void Start()
    {
        _dungeonGenerator = GetComponent<DungeonGenerator>();
        
        player.SetActive(false);
        _graph = _dungeonGenerator.GetDungeonGraph();
    }

    [Button]
    private void SpawnPlayer() //O(1)
    {
        player.transform.position = new Vector3(_graph.GetNodes()[0].center.x, transform.position.y + 1, _graph.GetNodes()[0].center.y);
        player.SetActive(true);
        
        Debug.Log("Spawned player");
    }
}
