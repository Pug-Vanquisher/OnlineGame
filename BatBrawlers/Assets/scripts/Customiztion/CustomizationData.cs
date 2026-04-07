using System;

[Serializable]
public class CustomizationData
{
    public string Nickname;
    public int PrimaryIndex;
    public int SecondaryIndex;
    public int FaceIndex;

    public CustomizationData()
    {
        Nickname = "Player";
        PrimaryIndex = 0;
        SecondaryIndex = 0;
        FaceIndex = 0;
    }

    public CustomizationData(string nickname, int primaryIndex, int secondaryIndex, int faceIndex)
    {
        Nickname = nickname;
        PrimaryIndex = primaryIndex;
        SecondaryIndex = secondaryIndex;
        FaceIndex = faceIndex;
    }

    public CustomizationData Clone()
    {
        return new CustomizationData(Nickname, PrimaryIndex, SecondaryIndex, FaceIndex);
    }
}