using System;
using Mirror;
using UnityEngine;

[RequireComponent(typeof(PlayerAppearance))]
public class PlayerProfileSync : NetworkBehaviour
{
    [SerializeField] private PlayerAppearance appearance;

    [SyncVar(hook = nameof(OnNicknameChanged))]
    private string syncedNickname = LocalCustomizationStorage.DefaultNickname;

    [SyncVar(hook = nameof(OnPrimaryChanged))]
    private int syncedPrimaryIndex = 0;

    [SyncVar(hook = nameof(OnSecondaryChanged))]
    private int syncedSecondaryIndex = 0;

    [SyncVar(hook = nameof(OnFaceChanged))]
    private int syncedFaceIndex = 0;

    public string Nickname => syncedNickname;
    public int PrimaryIndex => syncedPrimaryIndex;
    public int SecondaryIndex => syncedSecondaryIndex;
    public int FaceIndex => syncedFaceIndex;

    public event Action<string> NicknameUpdated;

    private void Reset()
    {
        appearance = GetComponent<PlayerAppearance>();
    }

    public override void OnStartClient()
    {
        ApplyCurrentAppearance();
        NotifyNicknameChanged();
    }

    public override void OnStartLocalPlayer()
    {
        SubmitSavedProfileToServer();
    }

    public void SubmitSavedProfileToServer()
    {
        if (!isLocalPlayer)
            return;

        CustomizationData localData = LocalCustomizationStorage.Load();

        if (appearance != null)
            localData = appearance.Normalize(localData);

        CmdSubmitProfile(
            localData.Nickname,
            localData.PrimaryIndex,
            localData.SecondaryIndex,
            localData.FaceIndex
        );
    }

    [Command]
    private void CmdSubmitProfile(string nickname, int primaryIndex, int secondaryIndex, int faceIndex)
    {
        CustomizationData incoming = new CustomizationData(
            nickname,
            primaryIndex,
            secondaryIndex,
            faceIndex
        );

        if (appearance != null)
            incoming = appearance.Normalize(incoming);

        syncedNickname = incoming.Nickname;
        syncedPrimaryIndex = incoming.PrimaryIndex;
        syncedSecondaryIndex = incoming.SecondaryIndex;
        syncedFaceIndex = incoming.FaceIndex;
    }

    private void OnNicknameChanged(string oldValue, string newValue)
    {
        NotifyNicknameChanged();
        ApplyCurrentAppearance();
    }

    private void OnPrimaryChanged(int oldValue, int newValue)
    {
        ApplyCurrentAppearance();
    }

    private void OnSecondaryChanged(int oldValue, int newValue)
    {
        ApplyCurrentAppearance();
    }

    private void OnFaceChanged(int oldValue, int newValue)
    {
        ApplyCurrentAppearance();
    }

    private void ApplyCurrentAppearance()
    {
        if (appearance == null)
            return;

        CustomizationData data = new CustomizationData(
            string.IsNullOrWhiteSpace(syncedNickname) ? LocalCustomizationStorage.DefaultNickname : syncedNickname,
            syncedPrimaryIndex,
            syncedSecondaryIndex,
            syncedFaceIndex
        );

        appearance.ApplyAppearance(data);
    }

    private void NotifyNicknameChanged()
    {
        string validNickname = string.IsNullOrWhiteSpace(syncedNickname)
            ? LocalCustomizationStorage.DefaultNickname
            : syncedNickname;

        NicknameUpdated?.Invoke(validNickname);
    }

    public CustomizationData GetCurrentData()
    {
        return new CustomizationData(
            string.IsNullOrWhiteSpace(syncedNickname) ? LocalCustomizationStorage.DefaultNickname : syncedNickname,
            syncedPrimaryIndex,
            syncedSecondaryIndex,
            syncedFaceIndex
        );
    }

    [Server]
    public void ServerApplyProfile(CustomizationData incoming)
    {
        if (incoming == null)
            incoming = LocalCustomizationStorage.CreateDefault();

        if (appearance != null)
            incoming = appearance.Normalize(incoming);

        syncedNickname = incoming.Nickname;
        syncedPrimaryIndex = incoming.PrimaryIndex;
        syncedSecondaryIndex = incoming.SecondaryIndex;
        syncedFaceIndex = incoming.FaceIndex;

        ApplyCurrentAppearance();
        NotifyNicknameChanged();
    }
}