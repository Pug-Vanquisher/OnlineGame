using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LobbyUiController : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private OnlineRoomNetworkManager networkManager;

    [Header("Host Controls")]
    [SerializeField] private GameObject hostControlsRoot;
    [SerializeField] private Button startGameButton;

    [Header("Client Controls")]
    [SerializeField] private GameObject clientControlsRoot;
    [SerializeField] private Button readyButton;
    [SerializeField] private TMP_Text readyButtonText;

    [Header("Shared UI")]
    [SerializeField] private TMP_Text selectedLevelText;
    [SerializeField] private TMP_Text playersInfoText;

    private LobbyPlayer localLobbyPlayer;
    private LobbyState lobbyState;

    private void Start()
    {
        if (networkManager == null)
            networkManager = FindFirstObjectByType<OnlineRoomNetworkManager>();

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void Update()
    {
        if (localLobbyPlayer == null)
            localLobbyPlayer = FindLocalLobbyPlayer();

        if (lobbyState == null)
            lobbyState = LobbyState.Instance;

        RefreshUi();
    }

    public void OnReadyButtonPressed()
    {
        if (localLobbyPlayer == null)
            return;

        localLobbyPlayer.ToggleReady();
    }

    public void OnStartGamePressed()
    {
        if (localLobbyPlayer == null)
            return;

        localLobbyPlayer.RequestStartGame();
    }

    public void SelectMap(int mapIndex)
    {
        if (localLobbyPlayer == null)
            return;

        localLobbyPlayer.SelectMap(mapIndex);
    }

    public void LeaveLobby()
    {
        if (networkManager == null)
            return;

        if (NetworkServer.active && NetworkClient.isConnected)
        {
            networkManager.StopHost();
        }
        else if (NetworkClient.isConnected)
        {
            networkManager.StopClient();
        }
    }

    private void RefreshUi()
    {
        if (localLobbyPlayer == null || lobbyState == null || networkManager == null)
            return;

        bool isHost = localLobbyPlayer.IsHostPlayer;

        if (hostControlsRoot != null)
            hostControlsRoot.SetActive(isHost);

        if (clientControlsRoot != null)
            clientControlsRoot.SetActive(!isHost);

        if (readyButtonText != null && !isHost)
            readyButtonText.text = localLobbyPlayer.IsReady ? "Отменить готовность" : "Готов";

        if (startGameButton != null)
            startGameButton.interactable = isHost && lobbyState.CanStartGame;

        if (selectedLevelText != null)
            selectedLevelText.text = networkManager.GetMapDisplayName(lobbyState.SelectedMapIndex);

        if (playersInfoText != null)
            playersInfoText.text = $"Игроки: {lobbyState.ReadyPlayers}/{lobbyState.TotalPlayers} готовы";
    }

    private LobbyPlayer FindLocalLobbyPlayer()
    {
        LobbyPlayer[] players = FindObjectsOfType<LobbyPlayer>();

        for (int i = 0; i < players.Length; i++)
        {
            if (players[i].isLocalPlayer)
                return players[i];
        }

        return null;
    }
}