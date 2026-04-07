using UnityEngine;

public static class LocalCustomizationStorage
{
    public const string DefaultNickname = "Player";

    private const string NicknameKey = "player_nickname";
    private const string PrimaryKey = "player_primary_index";
    private const string SecondaryKey = "player_secondary_index";
    private const string FaceKey = "player_face_index";

    public static CustomizationData Load()
    {
        if (!HasSavedData())
        {
            CustomizationData defaults = CreateDefault();
            Save(defaults);
            return defaults;
        }

        string nickname = PlayerPrefs.GetString(NicknameKey, DefaultNickname);
        int primary = PlayerPrefs.GetInt(PrimaryKey, 0);
        int secondary = PlayerPrefs.GetInt(SecondaryKey, 0);
        int face = PlayerPrefs.GetInt(FaceKey, 0);

        if (string.IsNullOrWhiteSpace(nickname))
            nickname = DefaultNickname;

        return new CustomizationData(nickname, primary, secondary, face);
    }

    public static void Save(CustomizationData data)
    {
        if (data == null)
            data = CreateDefault();

        string nickname = string.IsNullOrWhiteSpace(data.Nickname)
            ? DefaultNickname
            : data.Nickname.Trim();

        PlayerPrefs.SetString(NicknameKey, nickname);
        PlayerPrefs.SetInt(PrimaryKey, Mathf.Max(0, data.PrimaryIndex));
        PlayerPrefs.SetInt(SecondaryKey, Mathf.Max(0, data.SecondaryIndex));
        PlayerPrefs.SetInt(FaceKey, Mathf.Max(0, data.FaceIndex));
        PlayerPrefs.Save();
    }

    public static bool HasSavedData()
    {
        return PlayerPrefs.HasKey(NicknameKey)
            && PlayerPrefs.HasKey(PrimaryKey)
            && PlayerPrefs.HasKey(SecondaryKey)
            && PlayerPrefs.HasKey(FaceKey);
    }

    public static CustomizationData CreateDefault()
    {
        return new CustomizationData(DefaultNickname, 0, 0, 0);
    }
}