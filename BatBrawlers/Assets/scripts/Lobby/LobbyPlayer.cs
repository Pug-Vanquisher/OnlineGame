using System.Collections;
using Mirror;
using UnityEngine;

public class LobbyPlayer : NetworkRoomPlayer
{
    [SyncVar(hook = nameof(OnHostFlagChanged))]
    private bool isHostPlayer;

    [Header("Visual")]
    [SerializeField] private GameObject visualRoot;

    private bool hostAutoReadySent;

    public bool IsReady => readyToBegin;
    public bool IsHostPlayer => isHostPlayer;

    public override void OnStartLocalPlayer()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        StartCoroutine(TryAutoReadyHostRoutine());
    }

    public override void OnStartServer()
    {
        base.OnStartServer();

        OnlineRoomNetworkManager roomManager = NetworkManager.singleton as OnlineRoomNetworkManager;
        if (roomManager != null)
            roomManager.ServerNotifyRoomPopulationChanged();
    }

    public override void OnStopServer()
    {
        base.OnStopServer();

        OnlineRoomNetworkManager roomManager = NetworkManager.singleton as OnlineRoomNetworkManager;
        if (roomManager != null)
            roomManager.ServerNotifyRoomPopulationChanged();
    }

    [Server]
    public void ServerInitialize(bool hostPlayer)
    {
        isHostPlayer = hostPlayer;
    }

    public void ToggleReady()
    {
        if (!isLocalPlayer || isHostPlayer)
            return;

        CmdChangeReadyState(!readyToBegin);
    }

    public void SelectMap(int mapIndex)
    {
        if (!isLocalPlayer || !isHostPlayer)
            return;

        CmdSelectMap(mapIndex);
    }

    public void RequestStartGame()
    {
        if (!isLocalPlayer || !isHostPlayer)
            return;

        CmdRequestStartGame();
    }

    [Command]
    private void CmdSelectMap(int mapIndex)
    {
        if (!isHostPlayer)
            return;

        if (LobbyState.Instance != null)
            LobbyState.Instance.ServerSetSelectedMap(mapIndex);
    }

    [Command]
    private void CmdRequestStartGame()
    {
        if (!isHostPlayer)
            return;

        OnlineRoomNetworkManager manager = NetworkManager.singleton as OnlineRoomNetworkManager;
        if (manager != null)
            manager.ServerStartSelectedMap();
    }

    public override void OnClientEnterRoom()
    {
        base.OnClientEnterRoom();

        if (visualRoot != null)
            visualRoot.SetActive(true);

        ApplyPedestalTransform();
    }

    public override void OnClientExitRoom()
    {
        base.OnClientExitRoom();

        if (visualRoot != null)
            visualRoot.SetActive(false);
    }

    public override void IndexChanged(int oldIndex, int newIndex)
    {
        base.IndexChanged(oldIndex, newIndex);
        ApplyPedestalTransform();
    }

    public override void ReadyStateChanged(bool oldReadyState, bool newReadyState)
    {
        base.ReadyStateChanged(oldReadyState, newReadyState);
    }

    private void OnHostFlagChanged(bool oldValue, bool newValue)
    {
        if (isLocalPlayer && newValue)
            StartCoroutine(TryAutoReadyHostRoutine());
    }

    private IEnumerator TryAutoReadyHostRoutine()
    {
        if (hostAutoReadySent)
            yield break;

        float timeout = 3f;
        float timer = 0f;

        while (!isHostPlayer && timer < timeout)
        {
            timer += Time.deltaTime;
            yield return null;
        }

        if (!isLocalPlayer || !isHostPlayer || hostAutoReadySent)
            yield break;

        hostAutoReadySent = true;
        CmdChangeReadyState(true);
    }

    private void ApplyPedestalTransform()
    {
        if (LobbyPedestalManager.Instance == null)
            return;

        Transform pedestal = LobbyPedestalManager.Instance.GetPedestal(index);
        if (pedestal == null)
            return;

        transform.SetPositionAndRotation(pedestal.position, pedestal.rotation);
    }
}