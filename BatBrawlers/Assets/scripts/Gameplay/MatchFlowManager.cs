using System.Collections;
using Mirror;
using Mirror.Examples.MultipleMatch;
using UnityEngine;

public class MatchFlowManager : NetworkBehaviour
{
    public static MatchFlowManager Instance { get; private set; }

    [Header("Timing")]
    [SerializeField] private float returnToLobbyDelay = 10f;

    [SyncVar] private bool roundEnded;
    [SyncVar] private string winnerNickname = "";

    public bool RoundEnded => roundEnded;
    public string WinnerNickname => winnerNickname;

    private void Awake()
    {
        Instance = this;
    }

    public override void OnStartServer()
    {
        roundEnded = false;
        winnerNickname = "";
    }

    [Server]
    public void ServerTryFinish(ServerProcessing player)
    {
        if (roundEnded)
            return;

        if (player == null)
            return;

        PlayerProfileSync profile = player.GetComponent<PlayerProfileSync>();

        string winnerName = profile != null && !string.IsNullOrWhiteSpace(profile.Nickname)
            ? profile.Nickname
            : "Player";

        roundEnded = true;
        winnerNickname = winnerName;

        RpcShowWinner(winnerNickname);
        StartCoroutine(ServerReturnToLobbyAfterDelay());
    }

    [ClientRpc]
    private void RpcShowWinner(string nickname)
    {
        if (MatchUiController.Instance != null)
            MatchUiController.Instance.ShowWinner(nickname);
    }

    [Server]
    private IEnumerator ServerReturnToLobbyAfterDelay()
    {
        yield return new WaitForSeconds(returnToLobbyDelay);

        OnlineRoomNetworkManager manager = NetworkManager.singleton as OnlineRoomNetworkManager;
        if (manager != null)
            manager.ServerReturnToLobby();
    }
}