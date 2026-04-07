using UnityEngine;

public class CheckpointManager : MonoBehaviour
{
    public static CheckpointManager Instance { get; private set; }

    [SerializeField] private CheckpointZone[] checkpoints;

    public int Count => checkpoints == null ? 0 : checkpoints.Length;
    public int FirstCheckpointIndex => Count > 0 ? 0 : -1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        for (int i = 0; i < checkpoints.Length; i++)
        {
            if (checkpoints[i] != null)
                checkpoints[i].SetIndex(i);
        }
    }

    public bool IsValidIndex(int index)
    {
        return index >= 0 && index < Count;
    }

    public Transform GetSpawnPoint(int index)
    {
        if (!IsValidIndex(index))
            return null;

        return checkpoints[index].SpawnPoint;
    }
}