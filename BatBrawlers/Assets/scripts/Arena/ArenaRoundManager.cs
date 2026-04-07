using System.Collections;
using System.Collections.Generic;
using System.Text;
using Mirror;
using UnityEngine;

public class ArenaRoundManager : NetworkBehaviour
{
    public static ArenaRoundManager Instance { get; private set; }

    [Header("Rules")]
    [SerializeField] private int roundsToWinMatch = 3;
    [SerializeField] private float roundEndDelay = 4f;
    [SerializeField] private float matchEndDelay = 10f;

    [SyncVar] private bool roundEnded;
    [SyncVar] private bool matchEnded;
    [SyncVar] private int currentRound;
    [SyncVar] private string roundWinnerNickname = "";
    [SyncVar] private string matchWinnerNickname = "";

    private readonly Dictionary<uint, int> roundWins = new Dictionary<uint, int>();

    public bool RoundEnded => roundEnded;
    public bool MatchEnded => matchEnded;
    public int CurrentRound => currentRound;

    private void Awake()
    {
        Instance = this;
    }

    public override void OnStartServer()
    {
        roundEnded = false;
        matchEnded = false;
        currentRound = 0;
        roundWinnerNickname = "";
        matchWinnerNickname = "";

        StartCoroutine(ServerStartRoundRoutine());
    }

    [Server]
    public void ServerTryEliminatePlayer(ServerProcessing player)
    {
        if (player == null || roundEnded || matchEnded)
            return;

        if (player.IsEliminatedForRound)
            return;

        player.ServerEliminateForRound();
        ServerCheckRoundWinner();
    }

    [Server]
    private void ServerCheckRoundWinner()
    {
        List<ServerProcessing> alivePlayers = GetAlivePlayers();

        if (alivePlayers.Count > 1)
            return;

        if (alivePlayers.Count == 0)
            return;

        ServerProcessing winner = alivePlayers[0];
        PlayerProfileSync profile = winner.GetComponent<PlayerProfileSync>();

        string winnerName = profile != null && !string.IsNullOrWhiteSpace(profile.Nickname)
            ? profile.Nickname
            : "Player";

        roundEnded = true;
        roundWinnerNickname = winnerName;

        NetworkIdentity winnerIdentity = winner.GetComponent<NetworkIdentity>();
        if (winnerIdentity != null)
        {
            uint netId = winnerIdentity.netId;

            if (!roundWins.ContainsKey(netId))
                roundWins[netId] = 0;

            roundWins[netId]++;
        }

        ServerBroadcastHud();
        RpcShowRoundWinner(roundWinnerNickname);

        if (winnerIdentity != null && roundWins.TryGetValue(winnerIdentity.netId, out int wins) && wins >= roundsToWinMatch)
        {
            matchEnded = true;
            matchWinnerNickname = winnerName;

            RpcShowMatchWinner(matchWinnerNickname);
            StartCoroutine(ServerReturnToLobbyAfterDelay());
            return;
        }

        StartCoroutine(ServerRestartRoundAfterDelay());
    }

    [Server]
    private IEnumerator ServerRestartRoundAfterDelay()
    {
        yield return new WaitForSeconds(roundEndDelay);
        yield return ServerStartRoundRoutine();
    }

    [Server]
    private IEnumerator ServerReturnToLobbyAfterDelay()
    {
        yield return new WaitForSeconds(matchEndDelay);

        OnlineRoomNetworkManager manager = NetworkManager.singleton as OnlineRoomNetworkManager;
        if (manager != null)
            manager.ServerReturnToLobby();
    }

    [Server]
    private IEnumerator ServerStartRoundRoutine()
    {
        yield return null;

        currentRound++;
        roundEnded = false;
        roundWinnerNickname = "";

        ServerProcessing[] players = FindObjectsOfType<ServerProcessing>();

        for (int i = 0; i < players.Length; i++)
        {
            Transform spawnPoint = ArenaSpawnManager.Instance != null
                ? ArenaSpawnManager.Instance.GetSpawnPoint(i)
                : null;

            players[i].ServerReviveForRound(spawnPoint);
        }

        ServerBroadcastHud();
    }

    [Server]
    private void ServerBroadcastHud()
    {
        ServerProcessing[] players = FindObjectsOfType<ServerProcessing>();
        List<ServerProcessing> orderedPlayers = new List<ServerProcessing>(players);

        orderedPlayers.Sort((a, b) =>
        {
            PlayerProfileSync aProfile = a.GetComponent<PlayerProfileSync>();
            PlayerProfileSync bProfile = b.GetComponent<PlayerProfileSync>();

            string aName = aProfile != null ? aProfile.Nickname : "Player";
            string bName = bProfile != null ? bProfile.Nickname : "Player";

            return string.Compare(aName, bName, System.StringComparison.Ordinal);
        });

        StringBuilder sb = new StringBuilder();

        for (int i = 0; i < orderedPlayers.Count; i++)
        {
            ServerProcessing player = orderedPlayers[i];
            if (player == null)
                continue;

            NetworkIdentity identity = player.GetComponent<NetworkIdentity>();
            PlayerProfileSync profile = player.GetComponent<PlayerProfileSync>();

            string nickname = profile != null && !string.IsNullOrWhiteSpace(profile.Nickname)
                ? profile.Nickname
                : $"Player {i + 1}";

            int wins = 0;
            if (identity != null)
                roundWins.TryGetValue(identity.netId, out wins);

            sb.AppendLine($"{nickname} - {wins}");
        }

        RpcUpdateHud(currentRound, sb.ToString());
    }

    [ClientRpc]
    private void RpcUpdateHud(int round, string scoreBoardText)
    {
        if (ArenaUiController.Instance != null)
            ArenaUiController.Instance.UpdateHud(round, scoreBoardText);
    }

    [ClientRpc]
    private void RpcShowRoundWinner(string winnerName)
    {
        if (ArenaUiController.Instance != null)
            ArenaUiController.Instance.ShowRoundWinner(winnerName);
    }

    [ClientRpc]
    private void RpcShowMatchWinner(string winnerName)
    {
        if (ArenaUiController.Instance != null)
            ArenaUiController.Instance.ShowMatchWinner(winnerName);
    }

    [Server]
    private List<ServerProcessing> GetAlivePlayers()
    {
        ServerProcessing[] players = FindObjectsOfType<ServerProcessing>();
        List<ServerProcessing> alive = new List<ServerProcessing>();

        for (int i = 0; i < players.Length; i++)
        {
            if (!players[i].IsEliminatedForRound)
                alive.Add(players[i]);
        }

        return alive;
    }
}