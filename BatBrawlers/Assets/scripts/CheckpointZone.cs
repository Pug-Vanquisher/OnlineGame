using Mirror;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class CheckpointZone : MonoBehaviour
{
    [SerializeField] private Transform spawnPoint;

    private int checkpointIndex = -1;

    public Transform SpawnPoint => spawnPoint;
    public int CheckpointIndex => checkpointIndex;

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    public void SetIndex(int index)
    {
        checkpointIndex = index;
    }

    [ServerCallback]
    private void OnTriggerEnter(Collider other)
    {
        if (!other.TryGetComponent(out ServerProcessing player))
            return;

        player.TryActivateCheckpoint(checkpointIndex);
    }
}