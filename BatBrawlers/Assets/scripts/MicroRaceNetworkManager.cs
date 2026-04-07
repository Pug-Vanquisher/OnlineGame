using Mirror;
using UnityEngine;

public class MicroRaceNetworkManager : NetworkManager
{
    [SerializeField] private Transform[] spawnPoints;
    private int nextSpawnIndex;

    public override void OnServerAddPlayer(NetworkConnectionToClient conn)
    {
        Transform spawnPoint = null;

        if (spawnPoints != null && spawnPoints.Length > 0)
        {
            spawnPoint = spawnPoints[nextSpawnIndex % spawnPoints.Length];
            nextSpawnIndex++;
        }

        GameObject playerInstance = spawnPoint == null
            ? Instantiate(playerPrefab)
            : Instantiate(playerPrefab, spawnPoint.position, spawnPoint.rotation);

        NetworkServer.AddPlayerForConnection(conn, playerInstance);
    }
}