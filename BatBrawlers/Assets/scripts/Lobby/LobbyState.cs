using Mirror;
using UnityEngine;

public class LobbyState : NetworkBehaviour
{
    public static LobbyState Instance { get; private set; }

    [Header("Debug")]
    [Tooltip("Для тестов. Добавляет виртуальных готовых игроков. Например 1 = можно тестировать старт хостом в одиночку.")]
    [SerializeField] private int debugAdditionalReadyPlayers = 0;

    [SyncVar(hook = nameof(OnSelectedMapIndexChanged))]
    private int selectedMapIndex = 0;

    [SyncVar(hook = nameof(OnLobbyInfoChanged))]
    private int totalPlayers = 0;

    [SyncVar(hook = nameof(OnLobbyInfoChanged))]
    private int readyPlayers = 0;

    [SyncVar(hook = nameof(OnCanStartChanged))]
    private bool canStartGame = false;

    public int SelectedMapIndex => selectedMapIndex;
    public int TotalPlayers => totalPlayers;
    public int ReadyPlayers => readyPlayers;
    public bool CanStartGame => canStartGame;

    private void Awake()
    {
        Instance = this;
    }

    public override void OnStartServer()
    {
        selectedMapIndex = 0;
        ServerRecalculate();
    }

    [Server]
    public void ServerSetSelectedMap(int index)
    {
        OnlineRoomNetworkManager manager = NetworkManager.singleton as OnlineRoomNetworkManager;
        if (manager == null)
            return;

        if (!manager.IsValidMapIndex(index))
            return;

        selectedMapIndex = index;
    }

    [Server]
    public void ServerRecalculate()
    {
        LobbyPlayer[] players = FindObjectsOfType<LobbyPlayer>();

        int realPlayers = players.Length;
        int realReady = 0;

        for (int i = 0; i < players.Length; i++)
        {
            if (players[i].IsHostPlayer || players[i].IsReady)
                realReady++;
        }

        int fakeReadyPlayers = Mathf.Max(0, debugAdditionalReadyPlayers);

        totalPlayers = realPlayers + fakeReadyPlayers;
        readyPlayers = realReady + fakeReadyPlayers;

        canStartGame = totalPlayers >= 2 && readyPlayers == totalPlayers;
    }

    private void OnSelectedMapIndexChanged(int oldValue, int newValue) { }
    private void OnLobbyInfoChanged(int oldValue, int newValue) { }
    private void OnCanStartChanged(bool oldValue, bool newValue) { }
}