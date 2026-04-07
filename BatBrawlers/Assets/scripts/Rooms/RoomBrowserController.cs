using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;

public class RoomBrowserController : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private OnlineRoomNetworkManager networkManager;
    [SerializeField] private Transform roomListRoot;
    [SerializeField] private RoomListEntryView roomEntryPrefab;

    [Header("Create Room UI")]
    [SerializeField] private GameObject createRoomPanel;
    [SerializeField] private TMP_InputField roomNameInput;
    [SerializeField] private TMP_InputField hostAddressInput;

    [Header("Optional")]
    [SerializeField] private TMP_Text statusText;

    private bool isBusy;

    private void Start()
    {
        RefreshRooms();
    }

    public void RefreshRooms()
    {
        if (isBusy || networkManager == null)
            return;

        StartCoroutine(RefreshRoomsCoroutine());
    }

    public void OpenCreatePanel()
    {
        if (createRoomPanel != null)
            createRoomPanel.SetActive(true);
    }

    public void CloseCreatePanel()
    {
        if (createRoomPanel != null)
            createRoomPanel.SetActive(false);
    }

    public void ConfirmCreateRoom()
    {
        if (isBusy || networkManager == null)
            return;

        string roomName = roomNameInput != null ? roomNameInput.text : "Room";
        if (string.IsNullOrWhiteSpace(roomName))
            roomName = "Room";

        string manualHostAddress = hostAddressInput != null ? hostAddressInput.text : "";

        SetStatus("Создание комнаты...");
        networkManager.StartHostedRoom(roomName.Trim(), manualHostAddress);
    }

    public void JoinRoom(RoomInfoDto roomInfo)
    {
        if (isBusy || networkManager == null || roomInfo == null)
            return;

        SetStatus("Подключение к комнате...");
        networkManager.JoinListedRoom(roomInfo);
    }

    private IEnumerator RefreshRoomsCoroutine()
    {
        isBusy = true;
        SetStatus("Обновление списка комнат...");

        string url = $"{networkManager.BackendBaseUrl}/api/rooms";

        using UnityWebRequest request = UnityWebRequest.Get(url);
        yield return request.SendWebRequest();

        isBusy = false;

        if (request.result != UnityWebRequest.Result.Success)
        {
            SetStatus("Ошибка загрузки комнат");
            Debug.LogError($"Refresh rooms failed: {request.error}");
            yield break;
        }

        RoomListResponse response = JsonUtility.FromJson<RoomListResponse>(request.downloadHandler.text);
        RebuildRoomList(response);

        int count = response != null && response.rooms != null ? response.rooms.Length : 0;
        SetStatus($"Комнат найдено: {count}");
    }

    private void RebuildRoomList(RoomListResponse response)
    {
        if (roomListRoot == null || roomEntryPrefab == null)
            return;

        for (int i = roomListRoot.childCount - 1; i >= 0; i--)
            Destroy(roomListRoot.GetChild(i).gameObject);

        if (response == null || response.rooms == null)
            return;

        for (int i = 0; i < response.rooms.Length; i++)
        {
            RoomListEntryView entry = Instantiate(roomEntryPrefab, roomListRoot);
            entry.Bind(response.rooms[i], this);
        }
    }

    private void SetStatus(string value)
    {
        if (statusText != null)
            statusText.text = value;
    }
}