using System;

[Serializable]
public class RoomListResponse
{
    public RoomInfoDto[] rooms;
}

[Serializable]
public class RoomInfoDto
{
    public string roomId;
    public string roomName;
    public string hostName;
    public string hostAddress;
    public int port;
    public int currentPlayers;
    public int maxPlayers;
    public long createdAt;
    public long updatedAt;
}

[Serializable]
public class CreateRoomRequestDto
{
    public string roomName;
    public string hostName;
    public string hostAddress;
    public int port;
    public int maxPlayers;
}

[Serializable]
public class HeartbeatRequestDto
{
    public string roomId;
    public int currentPlayers;
}

[Serializable]
public class CloseRoomRequestDto
{
    public string roomId;
}