using Mirror;
using UnityEngine;

public class PlayerNetworkAudio : NetworkBehaviour
{
    public enum SharedSoundType
    {
        Jump = 0,
        Dash = 1,
        Death = 2,
        Attack = 3,
        Block = 4,
        Hit = 5,
        Scream = 6
    }

    [Header("Refs")]
    [SerializeField] private AudioSource sharedAudioSource;

    [Header("Shared Clips")]
    [SerializeField] private AudioClip jumpClip;
    [SerializeField] private AudioClip dashClip;
    [SerializeField] private AudioClip deathClip;
    [SerializeField] private AudioClip attackClip;
    [SerializeField] private AudioClip blockClip;
    [SerializeField] private AudioClip hitClip;
    [SerializeField] private AudioClip screamClip;

    [Header("Volumes")]
    [SerializeField][Range(0f, 1f)] private float jumpVolume = 1f;
    [SerializeField][Range(0f, 1f)] private float dashVolume = 1f;
    [SerializeField][Range(0f, 1f)] private float deathVolume = 1f;
    [SerializeField][Range(0f, 1f)] private float attackVolume = 1f;
    [SerializeField][Range(0f, 1f)] private float blockVolume = 1f;
    [SerializeField][Range(0f, 1f)] private float hitVolume = 1f;
    [SerializeField][Range(0f, 1f)] private float screamVolume = 1f;

    private void Reset()
    {
        sharedAudioSource = GetComponent<AudioSource>();
    }

    [Server]
    public void ServerPlayShared(SharedSoundType type)
    {
        RpcPlayShared((int)type);
    }

    [ClientRpc]
    private void RpcPlayShared(int typeValue)
    {
        if (sharedAudioSource == null)
            return;

        SharedSoundType type = (SharedSoundType)typeValue;

        AudioClip clip = GetClip(type);
        if (clip == null)
            return;

        sharedAudioSource.PlayOneShot(clip, GetVolume(type));
    }

    private AudioClip GetClip(SharedSoundType type)
    {
        switch (type)
        {
            case SharedSoundType.Jump: return jumpClip;
            case SharedSoundType.Dash: return dashClip;
            case SharedSoundType.Death: return deathClip;
            case SharedSoundType.Attack: return attackClip;
            case SharedSoundType.Block: return blockClip;
            case SharedSoundType.Hit: return hitClip;
            case SharedSoundType.Scream: return screamClip;
        }

        return null;
    }

    private float GetVolume(SharedSoundType type)
    {
        switch (type)
        {
            case SharedSoundType.Jump: return jumpVolume;
            case SharedSoundType.Dash: return dashVolume;
            case SharedSoundType.Death: return deathVolume;
            case SharedSoundType.Attack: return attackVolume;
            case SharedSoundType.Block: return blockVolume;
            case SharedSoundType.Hit: return hitVolume;
            case SharedSoundType.Scream: return screamVolume;
        }

        return 1f;
    }
}