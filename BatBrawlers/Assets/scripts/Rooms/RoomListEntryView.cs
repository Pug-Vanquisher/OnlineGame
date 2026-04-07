using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RoomListEntryView : MonoBehaviour
{
    [SerializeField] private TMP_Text roomNameText;
    [SerializeField] private TMP_Text playersText;
    [SerializeField] private Button joinButton;

    private RoomInfoDto roomInfo;
    private RoomBrowserController browserController;

    public void Bind(RoomInfoDto info, RoomBrowserController controller)
    {
        roomInfo = info;
        browserController = controller;

        if (roomNameText != null)
            roomNameText.text = info.roomName;

        if (playersText != null)
            playersText.text = $"{info.currentPlayers}/{info.maxPlayers}";

        if (joinButton != null)
        {
            joinButton.onClick.RemoveAllListeners();
            joinButton.onClick.AddListener(OnJoinClicked);
            joinButton.interactable = info.currentPlayers < info.maxPlayers;
        }
    }

    private void OnJoinClicked()
    {
        browserController?.JoinRoom(roomInfo);
    }
}