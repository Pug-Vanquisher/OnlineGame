using Mirror;
using TMPro;
using UnityEngine;

public class PlayerNicknameView : NetworkBehaviour
{
    [SerializeField] private PlayerProfileSync profileSync;
    [SerializeField] private TMP_Text nicknameText;
    [SerializeField] private GameObject nicknameBG;

    [Header("Optional")]
    [SerializeField] private bool hideForLocalOwner;

    private void Reset()
    {
        profileSync = GetComponent<PlayerProfileSync>();
    }

    private void Awake()
    {
        ApplyNickname();
    }

    public override void OnStartClient()
    {
        if (profileSync != null)
            profileSync.NicknameUpdated += HandleNicknameUpdated;

        ApplyNickname();

        bool shouldHide = hideForLocalOwner && isLocalPlayer;

        if (nicknameText != null)
            nicknameText.gameObject.SetActive(!shouldHide);

        if (nicknameBG != null)
            nicknameBG.SetActive(!shouldHide);
    }

    public override void OnStopClient()
    {
        if (profileSync != null)
            profileSync.NicknameUpdated -= HandleNicknameUpdated;
    }

    private void HandleNicknameUpdated(string newNickname)
    {
        ApplyNickname(newNickname);
    }

    private void ApplyNickname()
    {
        if (profileSync == null)
            return;

        string value = string.IsNullOrWhiteSpace(profileSync.Nickname)
            ? LocalCustomizationStorage.DefaultNickname
            : profileSync.Nickname;

        ApplyNickname(value);
    }

    private void ApplyNickname(string value)
    {
        if (nicknameText == null)
            return;

        nicknameText.text = value;
    }
}