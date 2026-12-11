using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class NPCSpawner : MonoBehaviour
{
    [SerializeField] private GameObject NPCPrefab;
    [SerializeField] private int npcCapacity = 10;
    [SerializeField] private List<NPCController> npcControllers = new (); // List of NPCControllers
    [SerializeField] private List<GameObject> spawnPoints;

    public void SetCapacity(int capacity)
    {
        npcCapacity = capacity;
    }

    [ContextMenu("Spawn NPCs")]
    public void SpawnNPCs()
    {
        SpawnNPC();
    }

    [ContextMenu("Despawn NPCs")]
    public void DespawnNPC()
    {
        while (npcControllers.Count > npcCapacity)
        {
            var npc = npcControllers.LastOrDefault();
            if(npc == null) { continue; }
            npcControllers.Remove(npc);
            Destroy(npc.gameObject);
        }
    }
    public void DespawnAll()
    {
        while (npcControllers.Count > 0)
        {
            var npc = npcControllers.LastOrDefault();
            if(npc == null) { break; }
            npcControllers.Remove(npc);
            Destroy(npc.gameObject);
        }
    }
    private void SpawnNPC()
    {
        while (npcCapacity > npcControllers.Count)
        {
            int index = Random.Range(0, spawnPoints.Count);
            Vector3 position = spawnPoints[index].transform.position + Random.insideUnitSphere;
            GameObject npc = Instantiate(NPCPrefab, position, Quaternion.identity);
            var npcController = npc.GetComponent<NPCController>();
            npcControllers.Add(npcController);
            npcController.transform.SetParent(transform);
        }
    }
    private void DispableNPCs()
    {
        foreach (var npc in npcControllers)
        {
            npc.gameObject.SetActive(false);
        }
    }
}
