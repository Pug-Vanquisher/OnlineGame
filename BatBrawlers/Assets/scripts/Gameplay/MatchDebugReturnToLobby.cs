using Mirror;
using UnityEngine;

public class MatchDebugReturnToLobby : MonoBehaviour
{
    [SerializeField] private KeyCode returnKey = KeyCode.F9;

    private OnlineRoomNetworkManager roomNetworkManager;

    private void Start()
    {
        roomNetworkManager = NetworkManager.singleton as OnlineRoomNetworkManager;
    }

    private void Update()
    {
        if (!Input.GetKeyDown(returnKey))
            return;

        if (!NetworkServer.active)
            return;

        if (roomNetworkManager == null)
            roomNetworkManager = NetworkManager.singleton as OnlineRoomNetworkManager;

        if (roomNetworkManager == null)
        {
            Debug.LogWarning("MatchDebugReturnToLobby: OnlineRoomNetworkManager not found.");
            return;
        }

        Debug.Log("MatchDebugReturnToLobby: F9 pressed by host. Returning to lobby...");
        roomNetworkManager.ServerReturnToLobby();
    }
}