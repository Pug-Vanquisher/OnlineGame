using UnityEngine;

public class ArenaSpawnManager : MonoBehaviour
{
    public static ArenaSpawnManager Instance { get; private set; }

    [SerializeField] private Transform[] spawnPoints;

    private void Awake()
    {
        Instance = this;
    }

    public Transform GetSpawnPoint(int index)
    {
        if (spawnPoints == null || spawnPoints.Length == 0)
            return null;

        if (index < 0)
            index = 0;

        return spawnPoints[index % spawnPoints.Length];
    }
}