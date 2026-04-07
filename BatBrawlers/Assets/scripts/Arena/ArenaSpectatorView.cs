using UnityEngine;

public class ArenaSpectatorView : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private AudioListener playerAudioListener;

    private Camera spectatorCamera;
    private AudioListener spectatorAudioListener;

    private void Start()
    {
        spectatorCamera = FindSpectatorCamera();
        if (spectatorCamera != null)
            spectatorCamera.gameObject.SetActive(false);

        spectatorAudioListener = spectatorCamera != null
            ? spectatorCamera.GetComponent<AudioListener>()
            : null;

        if (spectatorAudioListener != null)
            spectatorAudioListener.enabled = false;
    }

    public void SetSpectatorMode(bool enabled)
    {
        if (playerCamera != null)
            playerCamera.enabled = !enabled;

        if (playerAudioListener != null)
            playerAudioListener.enabled = !enabled;

        if (spectatorCamera != null)
            spectatorCamera.gameObject.SetActive(enabled);

        if (spectatorAudioListener != null)
            spectatorAudioListener.enabled = enabled;
    }

    private Camera FindSpectatorCamera()
    {
        ArenaSceneSpectatorCamera marker = FindFirstObjectByType<ArenaSceneSpectatorCamera>();
        return marker != null ? marker.GetComponent<Camera>() : null;
    }
}