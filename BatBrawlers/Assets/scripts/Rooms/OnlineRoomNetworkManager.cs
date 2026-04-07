using System;
using System.Collections;
using System.Text;
using kcp2k;
using Mirror;
using UnityEngine;
using UnityEngine.Networking;

public class OnlineRoomNetworkManager : NetworkRoomManager
{
    [Serializable]
    public class PublicIpResponse
    {
        public string ip;
    }

    [Serializable]
    public class MapDefinition
    {
        public string displayName;
        public string sceneName;
    }

    [Header("Backend")]
    [SerializeField] private string backendBaseUrl = "https://room-registry.vercel.app";
    [SerializeField] private float heartbeatIntervalSeconds = 120f;

    [Header("Room Settings")]
    [SerializeField] private int roomMaxPlayers = 5;

    [Header("Host Address Fallback")]
    [SerializeField] private string hostAddressOverride = "";
    [SerializeField] private string publicIpServiceUrl = "https://api.ipify.org?format=json";

    [Header("Maps")]
    [SerializeField] private MapDefinition[] maps;

    [Header("Refs")]
    [SerializeField] private KcpTransport kcpTransport;

    private string currentRoomId;
    private string pendingRoomName;
    private string pendingManualHostAddress;
    private string resolvedHostAddress;
    private Coroutine heartbeatCoroutine;

    private int hostConnectionId = -1;

    public string BackendBaseUrl => backendBaseUrl;
    public string CurrentRoomId => currentRoomId;
    public int CurrentPlayersCount => roomSlots == null ? 0 : roomSlots.Count;
    public int MapCount => maps == null ? 0 : maps.Length;

    private void Reset()
    {
        kcpTransport = GetComponent<KcpTransport>();
    }

    private void OnValidate()
    {
        maxConnections = roomMaxPlayers;
        minPlayers = Mathf.Max(2, minPlayers);
    }

    public bool IsValidMapIndex(int index)
    {
        return maps != null && index >= 0 && index < maps.Length;
    }

    public string GetMapDisplayName(int index)
    {
        if (!IsValidMapIndex(index))
            return "Unknown Map";

        return string.IsNullOrWhiteSpace(maps[index].displayName)
            ? maps[index].sceneName
            : maps[index].displayName;
    }

    public string GetMapSceneName(int index)
    {
        if (!IsValidMapIndex(index))
            return string.Empty;

        return maps[index].sceneName;
    }

    public void StartHostedRoom(string roomName, string manualHostAddressFromUi)
    {
        if (NetworkServer.active || NetworkClient.isConnected)
            return;

        if (string.IsNullOrWhiteSpace(roomName))
            roomName = "Room";

        pendingRoomName = roomName.Trim();
        pendingManualHostAddress = string.IsNullOrWhiteSpace(manualHostAddressFromUi)
            ? ""
            : manualHostAddressFromUi.Trim();

        StartHost();
    }

    public void JoinListedRoom(RoomInfoDto roomInfo)
    {
        if (roomInfo == null)
            return;

        if (NetworkServer.active || NetworkClient.isConnected)
            return;

        if (kcpTransport == null)
            kcpTransport = GetComponent<KcpTransport>();

        networkAddress = roomInfo.hostAddress;

        if (kcpTransport != null)
            kcpTransport.Port = (ushort)roomInfo.port;

        StartClient();
    }

    public override void OnRoomStartClient()
    {
        // RoomManager сам регистрирует roomPlayerPrefab.
        // Игровой prefab регистрируем явно, чтобы не ловить assetId-сюрпризы в build.
        if (playerPrefab != null)
            NetworkClient.RegisterPrefab(playerPrefab);
    }

    public override void OnRoomStartHost()
    {
        StartCoroutine(RegisterRoomCoroutine());
    }

    public override void OnRoomStopServer()
    {
        StopHeartbeat();

        if (!string.IsNullOrWhiteSpace(currentRoomId))
        {
            string roomIdToClose = currentRoomId;
            currentRoomId = null;
            StartCoroutine(CloseRoomCoroutine(roomIdToClose));
        }

        resolvedHostAddress = null;
        pendingManualHostAddress = null;
        hostConnectionId = -1;
    }

    public override void OnRoomServerDisconnect(NetworkConnectionToClient conn)
    {
        StartCoroutine(DeferredRoomPopulationRefresh());
    }

    public override GameObject OnRoomServerCreateRoomPlayer(NetworkConnectionToClient conn)
    {
        GameObject roomPlayerObject = Instantiate(roomPlayerPrefab.gameObject);
        LobbyPlayer lobbyPlayer = roomPlayerObject.GetComponent<LobbyPlayer>();

        bool isFirstPlayer = hostConnectionId < 0;
        if (isFirstPlayer)
            hostConnectionId = conn.connectionId;

        bool isHostPlayer = conn.connectionId == hostConnectionId;

        if (lobbyPlayer != null)
            lobbyPlayer.ServerInitialize(isHostPlayer);

        return roomPlayerObject;
    }

    public override GameObject OnRoomServerCreateGamePlayer(NetworkConnectionToClient conn, GameObject roomPlayer)
    {
        int spawnIndex = 0;

        LobbyPlayer lobbyPlayer = roomPlayer != null ? roomPlayer.GetComponent<LobbyPlayer>() : null;
        if (lobbyPlayer != null)
            spawnIndex = lobbyPlayer.index;

        Transform spawnPoint = ResolveGameplaySpawn(spawnIndex);

        Vector3 spawnPosition = spawnPoint != null ? spawnPoint.position : Vector3.zero;
        Quaternion spawnRotation = spawnPoint != null ? spawnPoint.rotation : Quaternion.identity;

        return Instantiate(playerPrefab, spawnPosition, spawnRotation);
    }

    public override bool OnRoomServerSceneLoadedForPlayer(NetworkConnectionToClient conn, GameObject roomPlayer, GameObject gamePlayer)
    {
        PlayerProfileSync roomProfile = roomPlayer != null ? roomPlayer.GetComponent<PlayerProfileSync>() : null;
        PlayerProfileSync gameProfile = gamePlayer != null ? gamePlayer.GetComponent<PlayerProfileSync>() : null;

        if (roomProfile != null && gameProfile != null)
            gameProfile.ServerApplyProfile(roomProfile.GetCurrentData());

        int spawnIndex = 0;

        LobbyPlayer lobbyPlayer = roomPlayer != null ? roomPlayer.GetComponent<LobbyPlayer>() : null;
        if (lobbyPlayer != null)
            spawnIndex = lobbyPlayer.index;

        Transform spawnPoint = ResolveGameplaySpawn(spawnIndex);
        if (spawnPoint != null)
        {
            ServerProcessing processing = gamePlayer.GetComponent<ServerProcessing>();
            if (processing != null)
            {
                processing.ServerPlaceAtSpawnPoint(spawnPoint);
            }
            else
            {
                CharacterController cc = gamePlayer.GetComponent<CharacterController>();
                if (cc != null)
                    cc.enabled = false;

                gamePlayer.transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);

                if (cc != null)
                    cc.enabled = true;
            }
        }

        return true;
    }

    private Transform ResolveGameplaySpawn(int index)
    {
        if (ArenaSpawnManager.Instance != null)
            return ArenaSpawnManager.Instance.GetSpawnPoint(index);

        if (GameSpawnManager.Instance != null)
            return GameSpawnManager.Instance.GetSpawnPoint(index);

        return null;
    }

    public override void OnRoomServerSceneChanged(string sceneName)
    {
        if (sceneName == RoomScene && LobbyState.Instance != null)
            LobbyState.Instance.ServerRecalculate();
    }

    public override void ReadyStatusChanged()
    {
        base.ReadyStatusChanged();

        if (LobbyState.Instance != null)
            LobbyState.Instance.ServerRecalculate();

        SendHeartbeatNow();
    }

    public override void OnRoomServerPlayersReady()
    {

    }

    [Server]
    public void ServerStartSelectedMap()
    {
        if (LobbyState.Instance != null && !LobbyState.Instance.CanStartGame)
            return;

        int selectedMapIndex = LobbyState.Instance != null ? LobbyState.Instance.SelectedMapIndex : 0;
        if (!IsValidMapIndex(selectedMapIndex))
            return;

        string targetScene = GetMapSceneName(selectedMapIndex);
        if (string.IsNullOrWhiteSpace(targetScene))
            return;

        GameplayScene = targetScene;
        StopRoomAdvertising();
        ServerChangeScene(GameplayScene);
    }

    [Server]
    public void ServerReturnToLobby()
    {
        ServerChangeScene(RoomScene);
    }

    [Server]
    public void ServerNotifyRoomPopulationChanged()
    {
        if (LobbyState.Instance != null)
            LobbyState.Instance.ServerRecalculate();

        SendHeartbeatNow();
    }

    public void StopRoomAdvertising()
    {
        StopHeartbeat();

        if (!string.IsNullOrWhiteSpace(currentRoomId))
        {
            string roomIdToClose = currentRoomId;
            currentRoomId = null;
            StartCoroutine(CloseRoomCoroutine(roomIdToClose));
        }
    }

    private IEnumerator DeferredRoomPopulationRefresh()
    {
        yield return null;
        ServerNotifyRoomPopulationChanged();
    }

    private IEnumerator RegisterRoomCoroutine()
    {
        if (kcpTransport == null)
            kcpTransport = GetComponent<KcpTransport>();

        yield return ResolveHostAddressCoroutine();

        if (string.IsNullOrWhiteSpace(resolvedHostAddress))
        {
            Debug.LogError("Не удалось определить адрес хоста для комнаты.");
            StopHost();
            yield break;
        }

        CreateRoomRequestDto requestBody = new CreateRoomRequestDto
        {
            roomName = pendingRoomName,
            hostName = LocalCustomizationStorage.Load().Nickname,
            hostAddress = resolvedHostAddress,
            port = kcpTransport != null ? kcpTransport.Port : 7777,
            maxPlayers = roomMaxPlayers
        };

        string url = $"{backendBaseUrl}/api/rooms/create";

        bool success = false;
        RoomInfoDto createdRoom = null;

        yield return SendPostRequest(
            url,
            requestBody,
            responseText =>
            {
                createdRoom = JsonUtility.FromJson<RoomInfoDto>(responseText);
                success = createdRoom != null && !string.IsNullOrWhiteSpace(createdRoom.roomId);
            },
            error =>
            {
                Debug.LogError($"Create room failed: {error}");
            });

        if (!success)
        {
            StopHost();
            yield break;
        }

        currentRoomId = createdRoom.roomId;
        StartHeartbeat();
    }

    private IEnumerator ResolveHostAddressCoroutine()
    {
        resolvedHostAddress = null;

        if (!string.IsNullOrWhiteSpace(pendingManualHostAddress))
        {
            resolvedHostAddress = pendingManualHostAddress.Trim();
            yield break;
        }

        if (!string.IsNullOrWhiteSpace(hostAddressOverride))
        {
            resolvedHostAddress = hostAddressOverride.Trim();
            yield break;
        }

        using UnityWebRequest request = UnityWebRequest.Get(publicIpServiceUrl);
        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"Failed to resolve public IP: {request.error}");
            yield break;
        }

        PublicIpResponse response = JsonUtility.FromJson<PublicIpResponse>(request.downloadHandler.text);

        if (response == null || string.IsNullOrWhiteSpace(response.ip))
        {
            Debug.LogError("Failed to parse public IP response.");
            yield break;
        }

        resolvedHostAddress = response.ip.Trim();
    }

    private void StartHeartbeat()
    {
        StopHeartbeat();

        if (!NetworkServer.active || string.IsNullOrWhiteSpace(currentRoomId))
            return;

        heartbeatCoroutine = StartCoroutine(HeartbeatLoop());
    }

    private void StopHeartbeat()
    {
        if (heartbeatCoroutine != null)
        {
            StopCoroutine(heartbeatCoroutine);
            heartbeatCoroutine = null;
        }
    }

    private IEnumerator HeartbeatLoop()
    {
        while (NetworkServer.active && !string.IsNullOrWhiteSpace(currentRoomId))
        {
            yield return HeartbeatCoroutine();
            yield return new WaitForSecondsRealtime(heartbeatIntervalSeconds);
        }
    }

    private void SendHeartbeatNow()
    {
        if (!NetworkServer.active || string.IsNullOrWhiteSpace(currentRoomId))
            return;

        StartCoroutine(HeartbeatCoroutine());
    }

    private IEnumerator HeartbeatCoroutine()
    {
        HeartbeatRequestDto body = new HeartbeatRequestDto
        {
            roomId = currentRoomId,
            currentPlayers = roomSlots == null ? 0 : roomSlots.Count
        };

        string url = $"{backendBaseUrl}/api/rooms/heartbeat";

        yield return SendPostRequest(
            url,
            body,
            null,
            error => Debug.LogWarning($"Heartbeat failed: {error}")
        );
    }

    private IEnumerator CloseRoomCoroutine(string roomId)
    {
        CloseRoomRequestDto body = new CloseRoomRequestDto
        {
            roomId = roomId
        };

        string url = $"{backendBaseUrl}/api/rooms/close";

        yield return SendPostRequest(
            url,
            body,
            null,
            error => Debug.LogWarning($"Close room failed: {error}")
        );
    }

    private IEnumerator SendPostRequest<T>(string url, T body, Action<string> onSuccess, Action<string> onError)
    {
        string json = JsonUtility.ToJson(body);
        byte[] jsonBytes = Encoding.UTF8.GetBytes(json);

        using UnityWebRequest request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
        request.uploadHandler = new UploadHandlerRaw(jsonBytes);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            string errorText = request.error;
            if (request.downloadHandler != null && !string.IsNullOrWhiteSpace(request.downloadHandler.text))
                errorText += "\n" + request.downloadHandler.text;

            onError?.Invoke(errorText);
            yield break;
        }

        onSuccess?.Invoke(request.downloadHandler.text);
    }
}